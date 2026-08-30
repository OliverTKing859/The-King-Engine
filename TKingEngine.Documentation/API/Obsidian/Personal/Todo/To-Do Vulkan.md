
# VulkanCommand

## 1. isRecording

### ⚠ Problem

```
private bool isRecording;
```

Die Klasse verwaltet mehrere CommandBuffer.

Aber nur **einen einzigen Recording-State**.

Das bedeutet:

```
Frame 0 -> Begin()

Frame 1 -> Begin()

Exception
```

Obwohl Vulkan das durchaus erlaubt.

### Lösung

Statt

```
bool isRecording;
```

besser

```
bool[] recordingStates;
```

oder

```
CommandBufferState[]
```

Langfristig sogar schöner.

---

## 2. Recorder besitzt Logger

Das ist Geschmackssache.

Der Recorder macht eigentlich nur

```
vkCmd...
```

Der Logger koppelt ihn an die Infrastruktur.

Architektonisch würde ich ihn trotzdem behalten.

Kein Änderungsbedarf.

---

## 3. CommandBuffer kennt MaxFramesInFlight

```
VulkanSynchronization.MaxFramesInFlight
```

Das erzeugt eine unnötige Kopplung.

Eleganter wäre

```
frameCount
```

im Konstruktor.

Dann wäre die Klasse universeller.

# VulkanExpension

## Architekturhinweis

`VulkanExtensions`

enthält momentan

```
InstanceExtensions
DeviceExtensions
```

UND

```
ToPointerArray()
FreePointerArray()
```

Das sind eigentlich zwei Verantwortlichkeiten.

Ich würde langfristig eher trennen in

```
VkExtensionNames
```

und

```
VkStringMarshaller
```

Ist aktuell aber **kein Problem**, eher eine zukünftige Verbesserung.

# VulkanInstance

## 1.

```
CreateInstance()
```

ist mittlerweile relativ groß.

Aktuell ok.

Später würde ich trennen in

```
CreateApplicationInfo()

CreateInstanceInfo()

CreateInstance()
```

Dann wird die Methode ungefähr halb so lang.

---

## 2.

```
"Create your Adventure"

"TKing Engine"
```

sind Hardcoded.

Langfristig besser

```
EngineInfo

ApplicationInfo

EngineVersion

GameName
```

aus einer zentralen Config beziehen.

---

## 3.

Die Klasse kennt

```
VulkanExtensions.InstanceExtensions
```

direkt.

Später könnte man Dependency Injection verwenden.

Momentan aber völlig akzeptabel.

# VulkanDevice

## ⚠️ 1. Klassenname "VulkanPhysicalLogicalDevice"

Der Name ist extrem lang.

Die Klasse macht genau:

- GPU auswählen
- Queue finden
- Device erzeugen

Ich würde langfristig eher so gehen

```
VulkanDevice
```

oder

```
VulkanLogicalDevice
```

denn

```
PhysicalDevice
```

ist nur ein Zwischenschritt.

---

## ⚠️ 2. CreateLogicalDevice()

Die Methode macht drei Aufgaben.

Sie

- erstellt QueueCreateInfos
- erstellt Device
- holt Queues

SRP wäre sauberer:

```
CreateQueueInfos()

↓

CreateLogicalDevice()

↓

RetrieveQueues()
```

Nicht notwendig.

Aber später bei

Timeline Semaphore

Compute Queue

Transfer Queue

Video Queue

wird die Methode riesig.

---

## ⚠️ 3. QueueFamily Suche

Momentan

```
TryFindQueueFamilies()
```

liefert

```
out graphics

out present
```

Später kommen

- Compute
- Transfer
- Sparse Binding
- Video Encode
- Video Decode

Ich würde stattdessen irgendwann

```
QueueFamilyIndices
```

als Struct zurückgeben.

Das skaliert wesentlich besser.

---

## ⚠️ 4. Logger Context

Hier

```
LogContext = "DeviceContext"
```

obwohl die Klasse

```
VulkanPhysicalLogicalDevice
```

heißt.

Das ist leicht verwirrend.

Ich würde

```
PhysicalLogicalDevice
```

oder

```
PhysicalDevice
```

verwenden.

---

# VulkanDebugMessenger

## Kleine Schwäche

Die Klasse übernimmt aktuell zwei Verantwortungen.

Lifecycle

- Extension laden
- Messenger erstellen
- Dispose

Logformatierung

```
VALIDATION
PERFORMANCE
GENERAL
```

Diese Formatierung gehört fachlich eher zu einem Logger oder Formatter.

Der Messenger sollte eigentlich nur

> Vulkan → ILogger

weiterreichen.

Nicht jedoch Kategorien erzeugen.

Das ist keine schlechte Architektur.

Ich würde ihr **9,5/10** geben.

---

## Zweite kleine Schwäche

```
private static readonly string LogContext = "DebugMessenger";
```

Das ist eigentlich Konfiguration.

Falls später mehrere Messenger existieren (GPU Validation, RenderDoc, GPU Assisted Validation...)

wäre ein konfigurierbarer Context eleganter.

Nicht nötig.

Nur Zukunftssicherheit.

---

# Pipeline & Graphic Pipeline

## ⚠️ Architekturproblem 1: Pipeline und PipelineLayout gekoppelt

Aktuell:

```
VulkanGraphicsPipeline
        |
        +-- Pipeline
        |
        +-- PipelineLayout
```

Das ist für ein kleines Backend okay.

Aber langfristig problematisch.

Warum?

Ein PipelineLayout wird normalerweise geteilt:

Beispiel:

```
PipelineLayout
       |
       +---- Forward Pipeline
       |
       +---- Shadow Pipeline
       |
       +---- Deferred Pipeline
```

Besser später:

```
VkPipelineLayout
        |
        + DescriptorSetLayouts
        + PushConstants


VkGraphicsPipeline
        |
        + VkPipeline
        + references PipelineLayout
```

---

## ⚠️ Architekturproblem 2: VulkanGraphicsPipeline macht zu viel

Aktuell:

```
VulkanGraphicsPipeline

- PipelineLayout erstellen
- Shader verbinden
- Vertex Layout
- Rasterizer
- Blend State
- Dynamic State
- Dispose
```

Für den Anfang okay.

Aber später:

Material-System:

```
Material
 |
 Shader
 |
 Descriptor Layout
```

Rendering:

```
RenderPass
 |
 Pipeline
```

wird schwer.

Langfristig:

```
VkPipelineBuilder

VkPipelineLayout

VkGraphicsPipeline
```

---

## ⚠️ Architekturproblem 3: Fehler bei Pointer Cleanup

Hier:

```
byte* entryPoint = (byte*)SilkMarshal.StringToPtr("main");
```

Wenn:

```
CreateGraphicsPipelines()
```

eine Exception wirft:

wird niemals:

```
SilkMarshal.Free()
```

aufgerufen.

Besser:

```
try
{
    ...
}
finally
{
    SilkMarshal.Free((nint)entryPoint);
}
```

---

# Vertex

## Architekturhinweis

⚠️ **Potenzielle Schwäche**

`Vertex` liegt unter:

```
TKingEngine.Abstractions.Infrastructure.Graphics
```

Aber:

```
using TKingEngine.Mathematics.Albredo;
```

Die Abstraction hängt direkt von einer konkreten Mathematikimplementierung ab.

Besser:

```
TKingEngine.Abstractions
 └── Mathematics
      └── Vector Types

TKingEngine.Graphics
 └── Vertex
```

oder langfristig:

```
Vertex
{
    Vector3 Position
    Vector4 Color
    Vector2 UV
}
```

mit eigenem Renderer-Datenmodell.

---

# VertexBuffer

## Architekturproblem

Aktuell:

```
VulkanVertexBuffer
        |
        |
 Host Visible Memory
```

Für kleine Tests okay.

Für CyA/Voxel Engine:

```
CPU Vertex Data
       |
       |
Staging Buffer
       |
       |
Transfer Queue
       |
       |
Device Local Vertex Buffer
```

---

## Empfehlung

Nicht jetzt umbauen.

Aber Architektur vorbereiten:

```
VkResource
|
├── VulkanBuffer
|
├── VulkanVertexBuffer
|
├── VulkanIndexBuffer
|
└── VulkanStagingBuffer
```

Der aktuelle `VulkanVertexBuffer` sollte später nicht alles machen.

# VertexMesh

## Architekturproblem

Aktuell:

```
Mesh
 |
 VertexBuffer
```

Später:

```
Mesh
 |
 ├── VertexBuffer
 ├── IndexBuffer
 ├── Material
 ├── SubMeshes
 ├── BoundingVolume
```

Das ist okay.

# VulkanScene

## Architekturproblem

Momentan:

```
VulkanScene
 |
 ├── erstellt Mesh
 |
 ├── erstellt Buffer
 |
 └── hält Mesh
```

Besser:

```
Asset Loader
      |
      v
Mesh
      |
      v
Scene
```

# VulkanResource (Ordnergesamt)

## 1. Größter Punkt

`VulkanScene` ist momentan kein reiner Scene Container.

Aktuell:

```
Scene = Factory + Container
```

Später:

```
Scene = Container
ResourceManager = Factory
```

---

## 2. VertexBuffer Name

Aktuell:

```
VulkanVertexBuffer
```

funktioniert.

Aber intern ist es:

```
HostVisible Vertex Upload Buffer
```

Später:

```
VulkanBuffer
     |
     ├── VertexBuffer
     ├── IndexBuffer
     └── StagingBuffer
```

---

## 3. Vertex Struktur

Für einen Voxel Renderer/CyA wird das später wahrscheinlich:

```
struct Vertex
{
    Vector3 Position;
    Vector3 Normal;
    Vector2 UV;
    Vector4 Color;
}
```

oder sogar:

```
struct VoxelVertex
{
    uint PackedData;
}
```

weil Minecraft-artige Engines stark von Packing profitieren.

---

# VulkanShaderModule

## Problem 1: Konstruktor macht Ressourcenallokation

### Bewertung:

⚠️ Kleine Architektur-Schwäche

Aktuell:

```
public VulkanShaderModule(...)
{
    ...
    Create(shaderPath);
}
```

Der Konstruktor macht:

- File IO
- Speicherallokation
- Vulkan API Call

Das macht Fehlerbehandlung schwieriger.

---

### Besser:

Factory Pattern:

```
VulkanShaderModule.Create(...)
```

oder:

```
ShaderModuleLoader
        |
        creates
        |
VulkanShaderModule
```

---

Warum?

Später bei:

- Shader Cache
- Hot Reload
- Async Loading

wird der Konstruktor hinderlich.

---

## Problem 2: Klasse kombiniert zwei Verantwortungen

Aktuell:

```
VulkanShaderModule

├── File System Loading
└── Vulkan Resource Management
```

Eigentlich zwei Verantwortungen.

---

Besser:

```
ShaderBinaryLoader

    |
    v

VulkanShaderModule
```

---

Beispiel:

```
byte[] spirv = ShaderLoader.Load(path);

new VulkanShaderModule(
    vk,
    device,
    spirv
);
```

---

Vorteile:

- einfacher Cache
- weniger Disk IO
- Hot Reload einfacher
- Tests leichter

---

## Problem 3: Dispose Robustheit

Aktuell:

```
if (Handle.Handle != 0)
```

funktioniert.

Aber:

```
vkApi.DestroyShaderModule(...)
```

sollte idealerweise nur passieren, wenn:

```
vkDevice != default
```

---

## Problem 4: Fehlende Finalizer-Unterstützung

Nicht zwingend notwendig.

Bei Vulkan Wrappern aber üblich:

```
SafeHandle
```

oder:

```
CriticalHandle
```

Langfristig könnte das besser sein.

---

# VulkanSurface

## Problem 1: Plattformlogik in VulkanSurface

### Aktuell:

```
VulkanSurface

if Windows
   CreateWin32Surface
```

---

### Bewertung:

⚠️ Funktioniert, aber skaliert schlecht.

Bei Linux:

```
VulkanSurface
 ├── Win32
 ├── X11
 ├── Wayland
 └── MacOS Metal Layer
```

wird die Klasse wachsen.

---

### Besser:

Ein Surface Factory Pattern:

```
VulkanSurfaceFactory

        |
        |
 --------------------
 |        |          |
Win32    X11     Wayland
```

Dann bleibt:

```
VulkanSurface
=
nur Resource Wrapper
```

---

## Problem 2: Klasse kennt Betriebssystem

Aktuell:

```
using System.Runtime.InteropServices;
```

Das bedeutet:

Infrastructure Vulkan Layer kennt Plattform.

Das ist eine leichte Vermischung.

---

Besser:

```
Window Module

kennt:
Windows/Linux/Mac


Vulkan Module

bekommt:
NativeSurfaceInfo
```

---

## Problem 3: Constructor erzeugt native Ressource

Wie bei `VulkanShaderModule`.

Aktuell:

```
new VulkanSurface(...)
```

führt sofort:

```
Extension Check
Surface Creation
Native Allocation
```

aus.

---

Für kleine Engine:

✅ okay

Für größere Engine:

Factory:

```
VulkanSurface.Create(...)
```

besser.

---

# VulkanSwapchain

## 🔴 1. Zu viele Verantwortlichkeiten (SRP)

Das ist der größte Punkt.

`VulkanSwapchain` macht momentan:

- erstellt VkSwapchainKHR
    
- wählt SurfaceFormat
    
- wählt PresentMode
    
- berechnet Extent
    
- holt Images
    
- erstellt ImageViews
    
- erstellt RenderPass
    
- erstellt Framebuffer
    
- zerstört alle Ressourcen
    
- hält Runtime-Daten
    

Das sind eigentlich **mehrere unterschiedliche Konzepte**.

Beispielsweise:

```
Swapchain
 ├── SwapchainHandle
 ├── SwapchainImages
 ├── ImageViews
 ├── RenderPass
 └── Framebuffers
```

Alle leben zwar zusammen, haben aber unterschiedliche Änderungsgründe.

**TODO**

> VulkanSwapchain besitzt zu viele Verantwortlichkeiten → Klassen aufteilen.

---

## 🟠 2. Factory + Resource gleichzeitig

Die Klasse ist gleichzeitig

```
Resource
```

und

```
Builder
```

Sie besitzt den Handle

und erzeugt ihn gleichzeitig.

Das ist meistens nicht optimal.

Oft sieht man:

```
SwapchainBuilder
↓

Swapchain
```

oder

```
SwapchainFactory
↓

Swapchain
```

---

## 🟠 3. Zu viel Vulkan-Wissen in einer Klasse

Sie kennt:

```
SurfaceFormat
PresentMode
ImageUsage
SharingMode
CompositeAlpha
Extent
QueueFamily
```

Das ist fast der komplette Vulkan-CreateInfo.

Dadurch wird sie später schwer erweiterbar.

Beispielsweise HDR.

Du hast sogar schon

```
ChooseSurfaceFormatWithHDR()
```

geschrieben.

Das zeigt eigentlich schon:

> Die Klasse kennt bereits zu viele Policies.

---

## 🟠 4. Auswahlalgorithmen gehören nicht zur Resource

Diese Methoden

```
ChooseSurfaceFormat()

ChooseSurfaceFormatWithHDR()

ChoosePresentMode()
```

sind keine Swapchain-Ressource.

Das sind Strategien.

Ich würde später eher sowas haben:

```
SwapchainSelector

oder

SwapchainPolicy

oder

SurfaceFormatSelector
```

Dann ist die Swapchain dumm.

Sie bekommt einfach

```
SurfaceFormat
PresentMode
Extent
```

fertig geliefert.

---

## 🟠 5. BuildInfo wird gespeichert

```
private SwapchainBuildInfo buildInfo;
```

Du speicherst ihn

```
this.buildInfo = buildInfo;
```

...

und benutzt ihn danach praktisch gar nicht.

Das riecht nach:

> "Vielleicht brauche ich ihn später."

Wenn nicht:

weg.

---

## 🟠 6. Build() macht sehr viel

```
Build()
{
CreateSwapchain()

RetrieveImages()

CreateImageViews()

CreateRenderPass()

CreateFrameBuffer()
}
```

Das ist schon fast eine Pipeline.

Man könnte später haben

```
SwapchainBuilder.Build()

↓

Swapchain
```

oder

```
SwapchainInitializer
```

---

## 🟠 7. RenderPass gehört semantisch nicht wirklich zur Swapchain

Das ist wahrscheinlich Geminis zweitgrößter Kritikpunkt.

Ein RenderPass hängt hauptsächlich ab von:

ColorFormat

DepthFormat

MSAA

LoadOps

StoreOps

Attachments

Nicht von der Swapchain selbst.

Die Swapchain liefert nur

```
ImageFormat
```

Mehr nicht.

---

## 🟠 8. Framebuffer ist ebenfalls eigene Ressource

Framebuffer hängt ab von

```
RenderPass

+

ImageViews

+

DepthImage

+

MSAAImage

+
Extent
```

Nicht direkt von der Swapchain.

---

## 🟠 9. Sehr viele private Methoden

Du hast ungefähr

```
CreateSwapchain()

CreateImageViews()

RetrieveSwapchainImages()

CreateRenderPass()

CreateFrameBuffer()

DestroyFrameBuffer()

DestroyRenderPass()

DestroyImageViews()

DestroyHandle()

ResetState()
```

Das ist schon fast ein kleiner Manager.

Wenn eine Klasse über 10–15 interne Operations hat, lohnt sich oft ein Split.

---

## 🟡 10. Build() ist nicht fehlertolerant

Wenn

```
CreateSwapchain()

funktioniert

aber

CreateImageViews()

crasht
```

dann bleiben Ressourcen liegen.

Sauberer wäre ungefähr:

```
try
{
...
}
catch
{
Destroy();
throw;
}
```

oder ein Scope-Guard/RAII-ähnliches Muster.

---

## 🟡 11. Keine IDisposable-Implementierung

Du hast

```
Destroy()
```

statt

```
Dispose()
```

Wenn alle GPU-Ressourcen

```
IDisposable
```

implementieren,

wird der Umgang einheitlicher.

---

## 🟡 12. Null-Forgiving

```
RenderPass!.Handle
```

Das `!` ist ein kleiner Hinweis:

> Der Compiler glaubt dir gerade nicht.

Das heißt meistens:

Die Initialisierungsreihenfolge könnte sauberer modelliert werden.

---

## 🟡 13. Build() darf mehrfach aufgerufen werden

Momentan gibt es nichts wie

```
if(alreadyBuilt)
```

oder

```
Destroy()
```

vorher.

Wenn jemand versehentlich

```
Build()

Build()
```

macht,

existieren alte Ressourcen noch.

---

## 🟡 14. Enge Kopplung

Die Klasse kennt konkret

```
VulkanRenderPass

VulkanFrameBuffer
```

anstatt abstrakter Ressourcen.

Das macht spätere Erweiterungen (Deferred Rendering, unterschiedliche Renderpässe, mehrere Pipelines) schwieriger.

---

## 🟢 Was ich **nicht** problematisch finde

Das hier finde ich gut:

- Build/Destroy klar getrennt
    
- Logging überall
    
- Ressourcen werden in richtiger Reihenfolge zerstört
    
- ImageViews vor Swapchain
    
- RenderPass vor Framebuffer
    
- gute XML-Dokumentation
    
- `in SwapchainBuildInfo`
    
- kleine private Methoden statt 1000 Zeilen in `Build()`
    

Das wirkt insgesamt strukturiert.

---

## Priorisierte TODO-Liste

Ich würde sie ungefähr so priorisieren:

1. 🔴 **SRP verbessern:** `VulkanSwapchain` in kleinere Verantwortlichkeiten aufteilen.
    
2. 🔴 **RenderPass und Framebuffer als eigenständige GPU-Ressourcen behandeln.**
    
3. 🟠 **SurfaceFormat-/PresentMode-/Extent-Auswahl in Selector/Policy-Klassen auslagern.**
    
4. 🟠 **Builder/Factory von der eigentlichen Ressource trennen.**
    
5. 🟠 **`BuildInfo` nicht dauerhaft speichern, wenn es nicht benötigt wird.**
    
6. 🟡 **`Build()` exception-sicher machen (Rollback bei Fehlern).**
    
7. 🟡 **`Dispose()` statt eigenem `Destroy()`-Muster prüfen.**
    
8. 🟡 **Mehrfaches `Build()` absichern.**
    
9. 🟡 **Kopplung an konkrete RenderPass-/Framebuffer-Klassen reduzieren.**
    

**Mein Gesamteindruck:** Die Klasse ist für eine erste Vulkan-Implementierung durchaus solide und gut lesbar. Geminis Kritik dürfte sich weniger auf offensichtliche Fehler beziehen als auf das Design: `VulkanSwapchain` übernimmt derzeit mehrere Rollen gleichzeitig. Das ist für kleine Projekte oft akzeptabel, wird aber mit Features wie HDR, MSAA, mehreren Fenstern oder einer Render-Graph-Architektur zunehmend zum Wartungsproblem.

---

# SwapchainManager

## 2. Kleinere Schwäche

Der `VulkanSwapchainManager` übernimmt momentan vier Verantwortungen:

- EventBus
- Swapchain Lifecycle
- Surface Query
- Swapchain Factory

Das verstößt leicht gegen das Single-Responsibility-Prinzip.

Ich würde später überlegen:

```
SwapchainManager

↓

SwapchainBuildInfoProvider

↓

SwapchainFactory

↓

VulkanSwapchain
```

Dadurch wird der Manager wesentlich kleiner.

Ich würde das aber **erst später** machen. Im aktuellen Entwicklungsstand ist das völlig in Ordnung.

---

## 3. Dispose

Ein kleiner Punkt:

Der Manager kennt den EventBus.

Das ist okay.

Aber theoretisch kennt er dadurch auch das Window-System.

Architektonisch ist das vertretbar, weil der EventBus eine Infrastruktur-Abhängigkeit ist und keine Window-Abhängigkeit.

---

# VulkanSync

## 1. Öffentliche Setter

Du hast

```
public Semaphore[] ImageAvailableSemaphores
{
    get;
    private set;
}
```

Der Setter wird nur im Konstruktor benutzt.

Architektonisch sauberer wäre

```
public Semaphore[] ImageAvailableSemaphores { get; }
```

gleiches gilt für

- RenderFinishedSemaphores
- InFlightFences

---

## 2. CreateRenderFinishedSemaphore()

Die Methode existiert ausschließlich wegen des Namens.

```
CreateSemaphore(...)
```

würde völlig ausreichen.

Ich würde entweder

Variante A

beide Methoden behalten

und später Timeline-Semaphores ergänzen.

oder

Variante B

CreateRenderFinishedSemaphore löschen.

---

# VulkanRendererBackend

## 1. VulkanContext wird langsam zu groß

Aktuell:

- Device Setup
- Swapchain
- Shader
- Pipeline
- Scene
- Renderer

Das ist noch akzeptabel als Composition Root.

Aber langfristig würde ich den Shader/Pipeline Aufbau auslagern:

```
VulkanContext
 |
 +-- VulkanFactory
       |
       +-- PipelineBuilder
       +-- ShaderManager
       +-- ResourceManager
```

---

## 2. RendererResources Lebenszyklus ungeklärt

Das ist momentan der größte echte Fehler.

Die Dokumentation behauptet Ownership.

Der Code besitzt es nicht.

---

## 3. CommandRecorder fehlt im Dispose

Kleiner Ressourcenfehler.

---

# Priorität der Änderungen

|Priorität|Änderung|
|---|---|
|🔴 Hoch|VulkanRendererResources Ownership klären|
|🔴 Hoch|Dispose vollständig machen|
|🟠 Mittel|VulkanCoreContext → VulkanContext|
|🟠 Mittel|Shader "kompiliert" → "lädt SPIR-V"|
|🟡 Niedrig|Context später aufteilen|

---

# VulkanRenderer

## Problem 1 — Renderer hat zu viele direkte Vulkan-Abhängigkeiten

Aktuell:

```
VulkanRenderer
 |
 |- Vk
 |- Device
 |- KhrSwapchain
 |- Queue
 |- CommandBuffer
 |- Synchronization
 |- Pipeline
 |- Scene
```

Der Renderer ist ein Orchestrator, aber er kennt trotzdem sehr viele Details.

---

## Risiko:

Später bei:

- Deferred Rendering
- Multiple Render Passes
- Shadow Pass
- Compute Pass
- Post Processing

wächst:

```
RenderFrame()
```

extrem.

Aktuell:

```
RenderFrame()
{
 Acquire
 Sync
 Record
 Bind Pipeline
 Bind Mesh
 Draw
 Submit
 Present
}
```

Später:

```
RenderFrame()
{
 ShadowPass()
 GeometryPass()
 LightingPass()
 PostProcess()
 UI()
 Present()
}
```

Die Klasse wird ein God Object.

---

## Empfehlung

Langfristig:

```
VulkanRenderer
        |
        |
        +-- FrameCoordinator
        |
        +-- RenderGraph
        |
        +-- PassScheduler
        |
        +-- VulkanSubmission
```

Aber aktuell für Triangle Rendering:

✅ Architektur akzeptabel.

---

## Architekturproblem `VulkanRendererResources`

Die Klasse sammelt zu viele Subsysteme:

```
Window
 |
Surface

GPU
 |
Device

Rendering
 |
Pipeline

Commands
 |
CommandPool
CommandBuffer

Scene
 |
Resources
```

Das ist fast dein kompletter Vulkan Backend State.

---

