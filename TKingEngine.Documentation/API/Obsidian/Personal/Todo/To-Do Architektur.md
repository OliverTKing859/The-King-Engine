
# Game Services
```csharp
public void LoadServices(IGameServices context)
```
brauche ich wirklich IGameServices als Context? Kann ich nicht direkt in die API zugreifen?

```mermaid
flowchart TD
    subgraph Root["Root / Composition"]
        EB["EngineBootstrap"]
        WM["WindowModule"]
        GM["GraphicsModule"]
        SM["ShaderModule"]
        RM["RendererModule"]
        TM["TextureModule (Ziel)"]
        MM["MeshModule (Ziel)"]
        MATM["MaterialModule (Ziel)"]
    end

    subgraph Window["Window"]
        IW["IWindow / IWindowContext"]
        NH["INativeWindowHandle"]
    end

    subgraph Shader["Shader"]
        SA["ShaderAsset"]
        SB["Compiled Shader Artifact"]
        SR["ShaderRegistry"]
    end

    subgraph Texture["Texture"]
        TA["TextureAsset"]
        PD["Pixel Data / Decoding / Mips"]
    end

    subgraph Mesh["Mesh"]
        MA["MeshAsset"]
        VD["Vertex / Index Data"]
    end

    subgraph Material["Material"]
        MAT["Material"]
        MP["Material Parameters"]
    end

    subgraph Renderer["Renderer"]
        RC["Render Context / Frame Context"]
        RD["Render Decisions / Draw Encoding"]
    end

    subgraph Graphics["TKE.Graphics = GPU Infrastructure"]
        GDEV["Graphics Device"]
        GPRES["Presentation Surface / Presenter"]
        GRES["GPU Resources: Buffer / Image / Sampler"]
        GPIPE["GPU Pipeline / Binding Model"]
        GCAP["Graphics Capabilities"]
    end

    subgraph Backend["Backend Implementations"]
        IGB["IGraphicsBackend / Resolver"]
        VK["Vulkan Backend"]
        GL["OpenGL Backend"]
        D3D["D3D12 Backend"]
    end

    EB --> WM
    EB --> GM
    EB --> SM
    EB --> RM
    EB --> TM
    EB --> MM
    EB --> MATM

    WM --> IW
    IW --> NH
    GM --> NH
    GM --> IGB

    SM --> SA
    SM --> SB
    SM --> SR

    TM --> TA
    TM --> PD

    MM --> MA
    MM --> VD

    MATM --> MAT
    MAT --> SA
    MAT --> TA
    MAT --> MP

    RM --> RC
    RM --> RD
    RD --> MAT
    RD --> MA
    RD --> GDEV
    RD --> GPIPE

    SB --> GPIPE
    PD --> GRES
    VD --> GRES

    IGB --> VK
    IGB --> GL
    IGB --> D3D

    VK --> GDEV
    VK --> GPRES
    VK --> GRES
    VK --> GPIPE
    VK --> GCAP

    GL --> GDEV
    GL --> GPRES
    GL --> GRES
    GL --> GPIPE
    GL --> GCAP

    D3D --> GDEV
    D3D --> GPRES
    D3D --> GRES
    D3D --> GPIPE
    D3D --> GCAP
```


# Aufgabe: TKE.Graphics neu strukturieren – Architekturplan und Blueprint

## Rolle

Du arbeitest als Software-Architekt für das TKingEngine-Projekt (TKE).

Deine Aufgabe ist es, die bestehende Architektur von TKE.Graphics zu analysieren und daraus einen konkreten, umsetzbaren Architekturplan zu erstellen.

**Wichtig:** Diese Aufgabe besteht aus zwei klar getrennten Phasen.

1. **Analyse und Planung**
    
2. **Erstellung eines strukturellen Blueprints**
    

In dieser Aufgabe darfst du **noch keine funktionale Implementierung schreiben**.

---

# Ausgangspunkt

Wir haben TKE.Graphics bisher teilweise als allgemeine Grafikschicht aufgebaut.

Dabei hat sich gezeigt, dass die aktuelle Struktur insbesondere durch `TKE.Graphics.Data` und die derzeitige Backend-Abstraktion zu vermischt ist.

Wir wollen Graphics jetzt grundlegend klarer definieren.

Das zentrale mentale Modell lautet:

> **TKE.Graphics ist ein Werkzeugkasten für GPU- und Presentation-Infrastruktur.**

Die Engine-Systeme verwenden diese Werkzeuge.

Beispielsweise:

Shader:

> Ich brauche einen Shader auf der GPU.

Graphics:

> Hier ist die Möglichkeit, einen GPU-Shader zu erstellen.

Texture:

> Ich habe Pixel und brauche GPU-Speicher.

Graphics:

> Hier ist ein Image / ImageView / Sampler.

Mesh:

> Ich habe Vertex- und Indexdaten.

Graphics:

> Hier sind GPU-Buffers.

Material:

> Ich muss Shader, Texturen und Parameter binden.

Graphics:

> Hier ist das Binding-System.

Renderer:

> Ich möchte einen Draw ausführen.

Graphics:

> Hier ist das Command-Encoding-/Rendering-System.

Backend:

> Ich setze diese Operationen in Vulkan, D3D12 oder OpenGL um.

---

# Architekturprinzip

Der wichtigste Grundsatz lautet:

> **TKE abstrahiert Engine-Konzepte, nicht konkrete Grafik-APIs.**

Wir wollen ausdrücklich **keine Vulkan-Abstraktion mit anderen Namen** bauen.

Die Graphics-API darf daher nicht einfach Vulkan-Konzepte 1:1 nachbauen.

Insbesondere soll nicht automatisch aus

- `VkCommandBuffer`
    
- `VkDescriptorSet`
    
- `VkPipeline`
    
- `VkImage`
    
- `VkBuffer`
    
- `VkSwapchain`
    

eine öffentliche TKE-Version werden.

Stattdessen muss jedes Konzept anhand seiner Bedeutung für die Engine begründet werden.

---

# Verantwortlichkeiten

Die folgende Trennung ist das Zielmodell.

## TKE.Graphics

Graphics stellt gemeinsame GPU-Infrastruktur bereit.

Graphics besitzt insbesondere Konzepte für:

- GPU Device
    
- Adapter / Capabilities
    
- Presentation
    
- GPU Resources
    
- Buffers
    
- Images
    
- Samplers
    
- Shader GPU-Repräsentation
    
- Pipelines
    
- Resource Binding
    
- Command Encoding
    
- Submission
    
- Backend-Abstraktion
    

Graphics besitzt **nicht**:

- Shader-Assets
    
- Shader-Dateiformate
    
- Texture-Import
    
- Mesh-Dateiformate
    
- Materiallogik
    
- Scene-Logik
    
- Renderentscheidungen
    
- Window-Lifecycle
    

---

## Shader

Shader besitzt:

- Shader-Assets
    
- ShaderStage
    
- Source
    
- Compiled Shader Artifacts
    
- Entry Points
    
- Reflection
    
- Compiler
    
- Shader Management
    

Shader soll keine Vulkan-, D3D12- oder OpenGL-Typen benötigen.

Shader soll nicht von einem allgemeinen `TKE.Graphics.Data.ShaderBinary` abhängig sein.

Die GPU-Repräsentation eines Shaders gehört dagegen zu Graphics.

Konzeptionell:

```text
Shader
    ↓
CompiledShaderArtifact
    ↓
GraphicsDevice
    ↓
GraphicsShaderModule
    ↓
Backend Shader
```

---

## Texture

Texture besitzt:

- Texture Asset
    
- Pixel/Image Data
    
- Texture Description
    
- Mipmap Policy
    
- Decoding / Import
    
- Texture Management
    

Graphics stellt die GPU-Repräsentation bereit:

```text
Texture
    ↓
GraphicsImage
    ↓
GraphicsImageView
    ↓
GraphicsSampler
    ↓
Backend Resource
```

---

## Mesh

Mesh besitzt:

- Mesh
    
- Vertex Data
    
- Index Data
    
- Vertex Layout
    
- Bounds
    
- Import / Asset-Verarbeitung
    

Graphics stellt GPU-Buffers bereit:

```text
Mesh
    ↓
GraphicsBuffer
    ↓
Backend Buffer
```

---

## Material

Material besitzt:

- Shader-Verknüpfung
    
- Parameter
    
- Texture Slots
    
- Material Description
    
- Engine-level Binding Information
    

Material darf keine API-spezifischen Konzepte wie

- Vulkan Descriptor Sets
    
- D3D12 Root Signatures
    
- OpenGL Uniform Locations
    

kennen.

Graphics stellt die Infrastruktur bereit, mit der diese Bindings umgesetzt werden.

---

## Renderer

Renderer entscheidet:

- Was wird gerendert?
    
- Wann wird es gerendert?
    
- In welcher Reihenfolge?
    
- Welche Meshes?
    
- Welche Materialien?
    
- Welche Pipelines?
    
- Welche Draws?
    

Renderer enthält keine Vulkan-/D3D12-/OpenGL-Logik.

Renderer verwendet Graphics zum Encoden und Ausführen der Renderoperationen.

---

## Window

Window besitzt:

- Window Lifecycle
    
- Window Size
    
- Resize
    
- Native Window Handle
    
- Window Events
    
- Window Context
    

Graphics besitzt nicht das Fenster.

Graphics muss lediglich in der Lage sein, eine neutrale Presentation-Verbindung zu einem Window herzustellen.

Konzeptionell:

```text
Window
    ↓
Presentation Description
    ↓
Graphics
    ↓
GraphicsSurface
    ↓
GraphicsPresenter
    ↓
Backend
```

---

# Gewünschte Graphics-Struktur

Prüfe insbesondere, ob folgende Struktur sinnvoll ist:

```text
TKE.Graphics
│
├── Device
│   ├── GraphicsDevice
│   ├── GraphicsAdapter
│   └── GraphicsCapabilities
│
├── Presentation
│   ├── GraphicsSurface
│   ├── GraphicsPresenter
│   ├── GraphicsExtent
│   └── PresentationDescription
│
├── Resources
│   ├── GraphicsBuffer
│   ├── GraphicsImage
│   ├── GraphicsImageView
│   ├── GraphicsSampler
│   └── GraphicsShaderModule
│
├── Pipeline
│   ├── GraphicsPipeline
│   ├── GraphicsPipelineDescription
│   └── GraphicsVertexLayout
│
├── Binding
│   ├── GraphicsResourceLayout
│   ├── GraphicsResourceSet
│   └── GraphicsBinding
│
├── Commands
│   ├── GraphicsCommandEncoder
│   ├── GraphicsRenderEncoder
│   └── GraphicsCommandSubmission
│
└── Backend
    ├── IGraphicsBackend
    ├── IGraphicsBackendFactory
    └── IGraphicsBackendResolver
```

Diese Struktur ist **kein Dogma**.

Wenn du bessere Namen oder eine bessere Aufteilung findest, begründe sie.

Verändere sie aber nicht nur aus Stilgründen.

---

# Besonders wichtig: Graphics.Data

Analysiere sämtliche Typen unter:

```text
TKE.Graphics.Data
```

Für jeden Typ muss entschieden werden:

1. Gehört er tatsächlich zu Graphics?
    
2. Gehört er zu Shader?
    
3. Gehört er zu Renderer/Core?
    
4. Gehört er zu Window/Presentation?
    
5. Braucht er überhaupt eine eigene Abstraktion?
    
6. Sollte er auf mehrere Konzepte aufgeteilt werden?
    

Insbesondere untersuchen:

- `GraphicsFrame`
    
- `GraphicsExtent`
    
- `GraphicsSurfaceInfo`
    
- `GraphicsNativeWindowHandle`
    
- `ShaderBinary`
    
- `ShaderStage`
    
- alle weiteren dort befindlichen Typen
    

Es soll **keinen neuen allgemeinen `Graphics.Data`-Sammelordner geben**, dessen Zweck lediglich darin besteht, Daten zwischen Systemen weiterzureichen.

Grundregel:

> Ein Typ gehört zu dem Bereich, dessen Bedeutung er beschreibt – nicht zu dem Bereich, durch den er zufällig transportiert wird.

---

# GraphicsManager

Analysiere auch den bestehenden:

```text
GraphicsModule
GraphicsManager
```

Der `GraphicsManager` soll nicht automatisch verschwinden.

Prüfe stattdessen, ob folgende Rolle sinnvoll ist:

```text
TKE.Modules.Graphics
        │
        ▼
GraphicsModule
        │
        ▼
GraphicsManager
        │
        ▼
TKE.Graphics
        │
        ▼
GraphicsDevice
        │
        ▼
Backend
```

Dabei soll klar getrennt werden:

- Module Lifecycle
    
- Graphics Service / Manager
    
- eigentliche Graphics-Infrastruktur
    
- Backend
    

---

# Renderer und Graphics

Aktuell ist `RendererManager` teilweise nur ein Adapter zwischen `FrameContext` und `GraphicsFrame`.

Analysiere daher genau, was davon künftig wohin gehört.

Zielrichtung:

```text
EngineLoop
    ↓
Renderer
    ↓
GraphicsCommandEncoder
    ↓
GraphicsDevice / Presentation
    ↓
Backend
```

Der Renderer soll tatsächliche Renderentscheidungen übernehmen.

Graphics soll die Werkzeuge für die Ausführung bereitstellen.

---

# Backend

Das Backend soll die Graphics-Konzepte implementieren.

Beispiel:

```text
GraphicsBuffer
    ↓
VulkanBuffer
    ↓
VkBuffer
```

oder:

```text
GraphicsBuffer
    ↓
D3D12Buffer
    ↓
ID3D12Resource
```

oder:

```text
GraphicsBuffer
    ↓
OpenGLBuffer
    ↓
GLuint
```

Dasselbe Prinzip gilt für Images, Sampler, Pipeline, Commands, Presentation usw.

Das Backend darf API-spezifisch sein.

`TKE.Graphics` darf es nicht sein.

---

# OpenGL / Vulkan / D3D12

Die Architektur muss langfristig folgende Backends ermöglichen:

```text
Vulkan
D3D12
OpenGL
```

Dabei muss berücksichtigt werden, dass OpenGL ein anderes Ausführungsmodell besitzt als Vulkan und D3D12.

Deshalb soll nicht blind ein Vulkan-Modell als öffentliche Graphics-API übernommen werden.

Prüfe insbesondere:

- Command Encoding
    
- Resource Binding
    
- Pipeline
    
- Presentation
    
- Synchronisation
    
- Render Passes
    
- Resource Lifetime
    

und entscheide jeweils, ob eine gemeinsame Abstraktion sinnvoll ist.

---

# Phase 1 – Analyse und Plan

Bevor du Dateien veränderst:

1. Scanne das komplette Repository.
    
2. Analysiere die aktuellen Projekte und Dependencies.
    
3. Analysiere alle bestehenden Graphics-Typen.
    
4. Analysiere Shader, Texture, Mesh, Material, Renderer und Window.
    
5. Analysiere die bestehenden Module.
    
6. Analysiere Vulkan.
    
7. Analysiere bestehende Backend-Interfaces.
    
8. Analysiere Build/Wire/Activate/Runtime.
    
9. Identifiziere bestehende Abhängigkeiten und Zyklen.
    
10. Vergleiche den aktuellen Zustand mit dem Zielmodell.
    

Erstelle anschließend einen **konkreten Migrationsplan**.

Der Plan soll mindestens enthalten:

### 1. Zielarchitektur

Welche Projekte, Namespaces und Verantwortlichkeiten existieren anschließend?

### 2. Klassen-/Interface-Liste

Für jedes neue oder zu verschiebende Konzept:

```text
Name
Namespace
Typ
Verantwortung
Dependencies
Besitzer/Lifetime
```

### 3. Dependency Graph

Zeige explizit:

```text
Wer darf wen referenzieren?
Wer darf wen NICHT referenzieren?
```

### 4. Data Flow

Zeige beispielsweise:

```text
Window
    ↓
Presentation
    ↓
Graphics
    ↓
Backend
```

und:

```text
Shader
    ↓
GraphicsShaderModule
    ↓
Pipeline
```

sowie:

```text
Mesh
    ↓
GraphicsBuffer
    ↓
Renderer
```

### 5. Ownership

Für jedes GPU-/Engine-Objekt:

- Wer erstellt es?
    
- Wer besitzt es?
    
- Wer benutzt es?
    
- Wer zerstört es?
    
- Welche Lifetime hat es?
    

### 6. Migration

Zeige die Reihenfolge, in der die aktuelle Architektur in die Zielarchitektur überführt werden kann.

Die Schritte sollen klein und nachvollziehbar sein.

---

# Phase 2 – Blueprint erstellen

Nachdem der Plan erstellt wurde, sollst du **nur die strukturelle Architektur im Repository anlegen.**

Das bedeutet:

## Erlaubt

- neue Projekte anlegen
    
- Ordner anlegen
    
- Namespaces anlegen
    
- Klassen anlegen
    
- Interfaces anlegen
    
- Enums anlegen
    
- Records/Structs anlegen
    
- Properties definieren
    
- Methoden-Signaturen definieren
    
- Konstruktor-Signaturen definieren
    
- Dependency References anpassen
    
- grundlegende Vererbungen/Implementierungsbeziehungen definieren
    
- Interfaces miteinander verkabeln
    
- Dependency Injection Registrierungen als strukturelle Verkabelung vorbereiten
    
- XML-Dokumentationskommentare zur Beschreibung der Verantwortlichkeiten
    

## Nicht erlaubt

**Noch keine funktionale Implementierung.**

Insbesondere NICHT:

- Vulkan-Code
    
- D3D12-Code
    
- OpenGL-Code
    
- Silk.NET-Aufrufe
    
- GPU-Ressourcen tatsächlich erstellen
    
- Rendering implementieren
    
- Shader kompilieren
    
- Texturen laden
    
- Meshes laden
    
- Pipelines erstellen
    
- Command Buffer ausführen
    
- Backend-Verhalten implementieren
    
- Dummy-Implementierungen, die tatsächliches Verhalten vortäuschen
    
- komplexe Methodenlogik
    

Methoden dürfen zunächst beispielsweise so aussehen:

```csharp
public interface IGraphicsDevice
{
    GraphicsBuffer CreateBuffer(GraphicsBufferDescription description);
}
```

oder als Blueprint:

```csharp
public GraphicsBuffer CreateBuffer(...)
{
    throw new NotImplementedException();
}
```

Wenn eine Implementierung für die reine Verkabelung nicht notwendig ist, bevorzuge Interfaces und Signaturen.

---

# Blueprint bedeutet

Wir wollen am Ende ein Repository haben, bei dem man anhand der Dateien und Signaturen bereits erkennen kann:

```text
Wer besitzt was?
Wer benutzt was?
Welche Schicht kennt welche andere Schicht?
Welche Objekte existieren?
Wie kommunizieren sie?
Wo kommt später die Implementierung hin?
```

Der Code soll zu diesem Zeitpunkt **noch nichts Sinnvolles rendern oder ausführen**.

Wir bauen zuerst das Skelett.

---

# Besonders wichtig

Bitte nicht einfach möglichst viele Klassen erzeugen.

Jede Klasse muss eine klare Verantwortung besitzen.

Wenn du feststellst, dass ein Konzept noch nicht ausreichend definiert ist:

1. markiere es als offene Architekturentscheidung,
    
2. begründe das Problem,
    
3. schlage eine bevorzugte Lösung vor,
    
4. erstelle nicht einfach irgendeine Klasse dafür.
    

Ebenso dürfen vorgeschlagene Namen wie

- `GraphicsPresenter`
    
- `GraphicsCommandEncoder`
    
- `GraphicsResourceSet`
    
- `GraphicsImage`
    
- `GraphicsPipeline`
    

geändert werden, wenn du nach Analyse des tatsächlichen Repositories einen besseren Namen findest.

Die **Verantwortlichkeit ist wichtiger als der Name**.

---

# Harte Architekturregeln

Folgende Regeln müssen nach der Umstrukturierung gelten:

1. Kein allgemeines `TKE.Graphics.Data` als Datenablage.
    
2. Shader-spezifische Konzepte gehören nicht nach Graphics.
    
3. Texture-spezifische Asset-/Import-Konzepte gehören nicht nach Graphics.
    
4. Mesh-spezifische Asset-/Import-Konzepte gehören nicht nach Graphics.
    
5. Material darf keine konkrete Grafik-API kennen.
    
6. Renderer darf keine konkrete Grafik-API kennen.
    
7. Window besitzt den Window-Lifecycle.
    
8. Graphics besitzt GPU-Ressourcen und Presentation-Infrastruktur.
    
9. Backend besitzt konkrete API-Implementierungen.
    
10. Graphics darf nicht zu einer Vulkan-Abstraktion werden.
    
11. Engine-Konzepte sollen abstrahiert werden, nicht API-Typen.
    
12. Ownership und Lifetime müssen explizit nachvollziehbar sein.
    
13. Keine unnötigen Wrapper nur um bestehende Klassen umzubenennen.
    
14. Keine funktionale Implementierung in dieser Phase.
    

---

# Erwartetes Ergebnis

Am Ende dieser Aufgabe möchte ich zwei Dinge haben:

## A. Architekturplan

Eine klare Beschreibung der zukünftigen TKE.Graphics-Architektur inklusive:

- Projekte
    
- Namespaces
    
- Klassen
    
- Interfaces
    
- Dependencies
    
- Ownership
    
- Data Flow
    
- Backend-Struktur
    
- Migration
    

## B. Repository-Blueprint

Das Repository enthält anschließend das strukturelle Skelett der neuen Architektur:

```text
TKE.Graphics
    ├── Device
    ├── Presentation
    ├── Resources
    ├── Pipeline
    ├── Binding
    ├── Commands
    └── Backend

TKE.Modules.Shader
TKE.Modules.Texture
TKE.Modules.Mesh
TKE.Modules.Material
TKE.Modules.Renderer
TKE.Modules.Graphics
```

mit den notwendigen Klassen, Interfaces und Verkabelungen.

**Aber noch ohne funktionale Grafikimplementierung.**

---

# Wichtigste Leitfrage

Wenn du bei einer Architekturentscheidung unsicher bist, stelle dir diese Frage:

> **„Ist das ein Engine-Konzept, eine GPU-Ressource, eine Modulverantwortung oder eine konkrete API-Implementierung?“**

Danach soll der Typ entsprechend eingeordnet werden.

Das Ziel ist eine Architektur, bei der man später sagen kann:

> **Shader, Texture, Mesh, Material und Renderer beschreiben, WAS die Engine tun möchte.**

> **Graphics stellt die Werkzeuge bereit, mit denen dies auf der GPU möglich wird.**

> **Das Backend entscheidet, WIE Vulkan, D3D12 oder OpenGL diese Werkzeuge tatsächlich ausführen.** 
