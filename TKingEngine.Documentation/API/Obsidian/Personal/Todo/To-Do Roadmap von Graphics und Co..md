Genau. Jetzt haben wir eigentlich die **Architektur verstanden** – die entscheidende Frage ist nicht mehr „Was ist Graphics?“, sondern:

> **In welcher Reihenfolge bauen wir das Ganze um, ohne uns dabei selbst einen Abhängigkeits-Knoten zu bauen?**

Ich würde es bei TKE **nicht** als „Graphics komplett neu bauen und danach die anderen Module“ angehen. Wir bauen die Architektur **von unten nach oben**, aber immer entlang eines echten Nutzungsflusses.

## Der Plan

### Phase 0 – Architektur festnageln

Zuerst nichts Funktionales ändern.

Wir definieren:

```text
TKE.API
    ↑
TKE.Internal
    ↑
TKE.Composition
    ↑
TKE.Core
    ↑
TKE.Modules
    ├── Window
    ├── Graphics
    ├── Shader
    ├── Texture
    ├── Mesh
    ├── Material
    └── Renderer
             ↓
        TKE.Graphics
             ↓
      Graphics Backend
       ├── Vulkan
       ├── OpenGL
       └── D3D12
             ↓
       Silk.NET / Native API
```

Dabei ist die wichtigste Regel:

**Die Module beschreiben Engine-Bedeutung.  
Graphics beschreibt GPU-Fähigkeiten.  
Das Backend beschreibt die konkrete API.**

---

# Phase 1 – `TKE.Graphics` sauber machen

Das würde ich **als erstes wirklich implementieren**.

Nicht Vulkan neu schreiben.

Nicht rendern.

Erst die Sprache schaffen, die alle anderen Module später benutzen können.

Also ungefähr:

```text
TKE.Graphics
├── Device
├── Presentation
├── Resources
├── Pipeline
├── Binding
├── Commands
└── Backend
```

Zum Beispiel:

```text
IGraphicsDevice
GraphicsAdapter
GraphicsCapabilities

GraphicsSurface
GraphicsPresenter

GraphicsBuffer
GraphicsImage
GraphicsImageView
GraphicsSampler
GraphicsShaderModule

GraphicsPipeline
GraphicsPipelineDescription

GraphicsResourceLayout
GraphicsResourceSet
GraphicsBinding

GraphicsCommandEncoder
GraphicsRenderEncoder
GraphicsCommandSubmission

IGraphicsBackend
IGraphicsBackendFactory
IGraphicsBackendResolver
```

**Aber zunächst nur Verträge und Objekte.**

Noch kein:

```csharp
vkCreateBuffer(...)
```

Noch kein echter Vulkan-Code.

Das Ziel dieser Phase ist:

> Wir wissen exakt, **welche Fähigkeiten TKE.Graphics anbietet.**

---

# Phase 2 – `Graphics.Data` zerlegen

Das ist für mich ein sehr wichtiger Schritt.

Aktuell steckt dort beispielsweise:

```text
GraphicsExtent
GraphicsSurfaceInfo
GraphicsFrame
ShaderBinary
ShaderStage
```

Das wird auseinandergezogen.

### Presentation

```text
GraphicsExtent
PresentationDescription
GraphicsSurface
```

### Shader

```text
ShaderStage
ShaderBinary
CompiledShaderArtifact
```

wandern in den Shader-Bereich.

### Frame

`GraphicsFrame` würde ich wahrscheinlich **nicht einfach in Graphics verschieben**.

Denn ein Frame-Kontext ist eher Teil des Runtime-/Renderer-Flows.

Damit verschwindet das Konzept:

```text
TKE.Graphics.Data
```

als allgemeiner Daten-Mülleimer.

Das ist ein wichtiger Architekturgewinn.

---

# Phase 3 – Shader richtig anbinden

Danach kommt dein **ShaderModule**.

Der aktuelle Weg:

```text
ShaderLoader
    ↓
ShaderBinary aus TKE.Graphics.Data
    ↓
GraphicsBackend
```

wird zu:

```text
Shader Asset
    ↓
ShaderLoader
    ↓
Shader
    ↓
CompiledShaderArtifact
    ↓
GraphicsDevice
    ↓
GraphicsShaderModule
```

Und dann:

```text
GraphicsShaderModule
        ↓
     Backend
        ↓
 VulkanShaderModule
        ↓
   VkShaderModule
```

Damit ist Shader nicht mehr von `TKE.Graphics.Data` abhängig.

Das ist wahrscheinlich einer der ersten **echten Architektur-Schnittpunkte**, die wir sauber machen sollten.

---

# Phase 4 – Vulkan aus der alten Demo-Struktur lösen

Jetzt wird es interessant.

Der jetzige Vulkan-Code enthält noch Dinge wie:

```text
VulkanContext
VulkanScene
VulkanRenderer
```

und die Demo-Geometrie.

Das würde ich aufbrechen.

Nicht unbedingt alles löschen – sondern die Verantwortlichkeiten verschieben.

Aus:

```text
VulkanContext
 ├── Device
 ├── Swapchain
 ├── Pipeline
 ├── CommandBuffer
 ├── Scene
 └── Renderer
```

wird eher:

```text
GraphicsDevice
    ↓
VulkanDevice
```

```text
GraphicsPresenter
    ↓
VulkanPresenter
```

```text
GraphicsBuffer
    ↓
VulkanBuffer
```

```text
GraphicsPipeline
    ↓
VulkanPipeline
```

usw.

Der entscheidende Punkt:

**VulkanScene verschwindet als Engine-Konzept.**

Eine Testszene gehört später zum Renderer/Game – nicht zum Vulkan-Backend.

---

# Phase 5 – Mesh

Dann bauen wir den nächsten echten Verbraucher von Graphics.

```text
MeshModule
```

bekommt die Aufgabe:

```text
Mesh
 ├── VertexData
 ├── IndexData
 └── Layout
```

und erzeugt daraus GPU-Ressourcen:

```text
Mesh
   ↓
MeshModule
   ↓
IGraphicsDevice
   ↓
GraphicsBuffer
   ↓
VulkanBuffer
   ↓
VkBuffer
```

Damit testen wir gleichzeitig, ob unsere `GraphicsBuffer`-Abstraktion wirklich sinnvoll ist.

Wenn sie sich plötzlich wie ein Vulkan-Buffer anfühlt, wissen wir:

> Abstraktion falsch.

Dann korrigieren wir sie **jetzt**, nicht später.

---

# Phase 6 – Texture

Danach:

```text
TextureModule
```

mit:

```text
Texture
 ├── Width
 ├── Height
 ├── Format
 ├── MipLevels
 └── Pixel/Data source
```

und GPU-Seite:

```text
GraphicsImage
GraphicsImageView
GraphicsSampler
```

Flow:

```text
Texture
   ↓
TextureModule
   ↓
IGraphicsDevice
   ├── GraphicsImage
   ├── GraphicsImageView
   └── GraphicsSampler
          ↓
      Vulkan
```

Damit testen wir die zweite große Ressourcengruppe.

---

# Phase 7 – Material

Erst **danach** würde ich Material anfassen.

Denn jetzt haben wir:

```text
Shader
Texture
Mesh
Graphics Resources
```

Material kann dann sinnvoll beschreiben:

```text
Material
 ├── Shader
 ├── Parameters
 ├── Texture Slots
 └── Binding Definition
```

Graphics macht daraus:

```text
GraphicsResourceLayout
GraphicsResourceSet
GraphicsBinding
```

Und Vulkan entscheidet:

```text
Descriptor Set
Descriptor Pool
Descriptor Layout
...
```

D3D12 würde daraus beispielsweise Root Signatures/Descriptor Tables machen.

OpenGL würde das entsprechend anders lösen.

**Genau hier zeigt sich, ob unsere Architektur wirklich API-neutral ist.**

---

# Phase 8 – Renderer

Jetzt erst bekommt der Renderer seine eigentliche Bedeutung.

Nicht:

```text
RendererManager.Render()
    ↓
Backend.RenderFrame()
```

sondern:

```text
Renderer
    ↓
Was soll gerendert werden?
    ↓
Mesh
Material
Camera
Transform
...
    ↓
GraphicsCommandEncoder
    ↓
GraphicsRenderEncoder
    ↓
Draw(...)
    ↓
Graphics
    ↓
Backend
```

Der Renderer ist damit tatsächlich der **Dirigent**.

Graphics ist das **Instrumentarium**.

Das Backend ist der **Musiker**, der weiß, wie sein Instrument funktioniert. 😄

---

# Phase 9 – Window + Presentation endgültig verbinden

Erst wenn Graphics wirklich steht, würde ich Window und Presentation endgültig sauber verbinden.

Dann:

```text
Window
    │
    │ WindowHandle / Surface information
    ↓
GraphicsSurface
    ↓
GraphicsPresenter
    ↓
Backend
    ↓
Swapchain / Present mechanism
```

Wichtig:

**Window besitzt nicht die Swapchain.**

Window sagt im Grunde:

> „Hier ist mein Fenster bzw. meine native Oberfläche.“

Graphics sagt:

> „Okay, daraus mache ich eine präsentierbare GPU-Oberfläche.“

Das Backend entscheidet dann, wie das konkret funktioniert.

---

# Phase 10 – Renderer + Frame Loop

Erst dann bauen wir den tatsächlichen Render-Loop wieder zusammen:

```text
EngineLoop
    ↓
FrameContext
    ↓
Renderer
    ↓
GraphicsCommandEncoder
    ↓
GraphicsRenderEncoder
    ↓
Draw calls
    ↓
GraphicsCommandSubmission
    ↓
GraphicsPresenter
    ↓
Present
```

Und **hier** kommt wieder dein bestehender Lifecycle ins Spiel:

```text
Build
   ↓
Wire
   ↓
Activate
   ↓
Initialize
   ↓
Runtime
   ↓
Shutdown
```

Wir ersetzen also nicht deine gute Composition/Lifecycle-Architektur.

Wir setzen die neue Graphics-Architektur **darin** ein.

---

# Und danach?

Dann kommen die Dinge, die momentan noch gar nicht sinnvoll wären:

```text
Compute
Transfer
GPU synchronization
Resource lifetime
Command pools
Multiple frames in flight
Descriptor/resource caching
Pipeline caching
GPU memory management
Render passes
Render graphs
Multithreading
...
```

Das sind **spätere Ausbaustufen**.

Nicht jetzt.

---

## Der wichtigste Punkt des gesamten Plans

Ich würde TKE nicht nach dem Motto entwickeln:

> „Jetzt machen wir Graphics fertig.“

Sondern:

> **Wir bauen eine Fähigkeit und lassen anschließend ein Modul diese Fähigkeit wirklich benutzen.**

Also:

```text
Graphics-Vertrag
      ↓
Shader benutzt ihn
      ↓
Problem entdeckt?
      ↓
Graphics korrigieren
      ↓
Mesh benutzt ihn
      ↓
Problem entdeckt?
      ↓
Graphics korrigieren
      ↓
Texture benutzt ihn
      ↓
...
```

Dadurch entsteht die Abstraktion **aus echten Anforderungen** und nicht aus theoretischem Design.

---

## Die konkrete Reihenfolge

Wenn ich es auf eine tatsächliche Arbeitsliste herunterbreche:

```text
[01] Architektur/Abhängigkeiten festlegen
 ↓
[02] TKE.Graphics Blueprint erstellen
 ↓
[03] Graphics.Data beseitigen
 ↓
[04] GraphicsDevice + Backend-Verträge
 ↓
[05] Presentation
 ↓
[06] Shader-Domain entkoppeln
 ↓
[07] ShaderModule → GraphicsShaderModule
 ↓
[08] Vulkan-Backend an neue Graphics-Verträge anschließen
 ↓
[09] MeshModule + GraphicsBuffer
 ↓
[10] TextureModule + GraphicsImage/Sampler
 ↓
[11] MaterialModule + Binding
 ↓
[12] RendererModule
 ↓
[13] Window ↔ Graphics Presentation
 ↓
[14] echter Renderpfad
 ↓
[15] alte Demo-/Legacy-Strukturen entfernen
```

Und **erst danach** würde ich mich an die nächste große Baustelle machen.

Das Schöne daran ist: Wir bauen nicht einfach einen Haufen Interfaces. **Jede neue Schicht bekommt unmittelbar einen echten Nutzer.** Genau das passt meiner Meinung nach sehr gut zu deiner bisherigen TKE-Philosophie.