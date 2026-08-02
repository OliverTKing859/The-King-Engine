Das ist tatsächlich eine sehr sinnvolle Reihenfolge. Ich würde **jetzt nicht anfangen, mitten im Umbau einzelne Interfaces und Layer zu verschieben**, weil du sonst Gefahr läufst, zweimal umzubauen.

Dein Vorgehen hat eine klare Richtung:

```
V3.3 (aktueller Stand)
        |
        v
Vulkan dokumentieren
        |
        v
Architektur-Probleme sammeln
        |
        v
Refactoring-Plan
        |
        v
TKE Architektur V4.0
        |
        v
Code Migration
        |
        v
CyA Entwicklung
```

Das ist eigentlich genau der richtige Zeitpunkt dafür.

---

Was ich bei Vulkan besonders beachten würde:

Dokumentiere Vulkan **nicht als Engine-Architektur**, sondern als **externe Technologie-Architektur**.

Also ungefähr:

```
TKE.Infrastructure.Graphics.Vulkan

VkInstance
    |
PhysicalDevice
    |
LogicalDevice
    |
Queues
    |
Surface
    |
Swapchain
    |
RenderPass / Dynamic Rendering
    |
Pipeline
    |
CommandBuffer
    |
Synchronization
    |
Frame Rendering
```

Daneben immer die Frage:

> "Was davon ist ein Vulkan-Detail und was muss die Engine überhaupt wissen?"

Beispiel:

### Vulkan weiß:

```csharp
VkCommandBuffer
VkFence
VkSemaphore
VkPipeline
VkDescriptorSet
```

Engine weiß:

```csharp
ICommandBuffer
IRenderPipeline
ITexture
IShader
IMesh
```

oder vielleicht sogar weniger.

---

Und genau dadurch wirst du wahrscheinlich auch die API-Schicht finden.

Aktuell ist dein Problem:

```
TKE.Abstractions
    |
    +-- FrameContext
    +-- ITime
    +-- IRendererBackend
    +-- KeyCode
    +-- MouseButton
    +-- Module Interfaces
    +-- Backend Interfaces
    +-- interne Daten
```

Das ist eine "Alles-Schublade".

Die neue Richtung könnte eher werden:

```
TKE.API
 |
 +-- Graphics
 |      IRenderer
 |      ITexture
 |      IMesh
 |
 +-- Input
 |      IInput
 |
 +-- Window
 |      IWindow
 |
 +-- Game
        öffentliche Engine-Fassade


TKE.Internal
 |
 +-- Module Contracts
 +-- Lifecycle intern
 +-- Core Kommunikation
 +-- Runtime Daten
```

Aber das würde ich wirklich erst nach Vulkan entscheiden.

---

Eine Sache würde ich mir aber für die TODO-Liste markieren:

**"Jedes Interface bekommt einen Besitzer."**

Das ist wahrscheinlich die wichtigste Regel für V4.0.

Nicht:

> "Wo kann dieses Interface technisch liegen?"

Sondern:

> "Wer besitzt die Verantwortung dafür?"

Beispiele:

`FrameContext`

Aktuell:

```
Abstraction
```

Frage:
Wer besitzt es?

Antwort:

```
Core
```

Also wahrscheinlich:

```
TKE.API.Core.Frame?
```

oder intern:

```
TKE.Internal.Core.Frame
```

---

`IRendererBackend`

Frage:
Wer benutzt es?

Antwort:
Nur:

```
RendererModule
Infrastructure
```

Nicht das Game.

Also gehört es wahrscheinlich **nicht** in eine öffentliche API.

---

`ITexture`

Frage:
Wer braucht es?

Wenn CyA irgendwann sagt:

```csharp
texture = Assets.Load<Texture>("grass");
```

dann braucht das Game vielleicht:

```
ITextureHandle
```

Aber nicht:

```
IVulkanTexture
```

---

Das ist genau der Punkt, wo du gerade hinläufst:

Nicht jedes Interface ist automatisch eine API.

Viele Interfaces sind nur **interne Verträge zwischen Engine-Teilen**.

---

Und noch ein Gedanke zu deiner Projektstruktur:

Ich würde nicht sofort aus

```
TKingEngine
 ├ TKE.Abstraction
 ├ TKE.Core
 ├ TKE.Module
 ├ TKE.Root
 └ CyA
```

eine einzelne Engine-Projektdatei machen.

Deine Layer als eigene Projekte sind eigentlich ein Vorteil. Du kannst mit den Projekt-Referenzen erzwingen:

```
TKE.Core
    darf TKE.Internal
    darf TKE.API
    darf TKE.Math

CyA
    darf TKE.API
```

Die Compiler-Fehler helfen dir dann, Architektur einzuhalten.

---

Ich würde V4.0 also nicht als "alles neu" sehen, sondern eher:

**Architektur V3.3 = Fundament gegossen**

**Vulkan-Dokumentation = Belastungstest**

**Architektur V4.0 = endgültige Mauern setzen**

Danach wird der eigentliche Game-Teil deutlich angenehmer, weil du nicht mehr bei jedem neuen System (Chunk, Wetter, ECS, Shader, Assets) überlegen musst:

"Wo gehört das jetzt hin?"

Die Antwort kommt dann aus der Architektur.
