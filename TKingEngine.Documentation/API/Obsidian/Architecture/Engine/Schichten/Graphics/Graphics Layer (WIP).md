---
Datum: 07.09.2026
Siehe auch:
Tags:
  - Documentation
  - Graphics
  - Architecture
  - TKE
---

# TKE.Graphics Layer

`TKingEngine.Graphics` ist die fundamentale Graphics-Schicht der TKingEngine. Sie enthaelt backend-neutrale Graphics-Daten und -Vertraege sowie die konkreten GPU-API-Implementierungen. Engine-Lifecycle, Window-Orchestrierung und die oeffentliche Facade liegen bewusst ausserhalb dieser Assembly.

## Assembly-Grenze

`TKingEngine.Graphics` besitzt ausschliesslich ProjectReferences auf:

```text
TKingEngine.API
TKingEngine.Mathematics
```

Insbesondere besitzt die Assembly keine Abhaengigkeit auf:

```text
TKingEngine.Infrastructure
TKingEngine.Internal
TKingEngine.Modules
TKingEngine.Root
WindowModule oder IWindowContext
EngineLoop oder FrameContext
IEventBus oder WindowResizedEvent
```

Interne Graphics-Typen werden gezielt ueber `InternalsVisibleTo` fuer `TKingEngine.Modules` und `TKingEngine.Root` freigegeben. Diese Freigabe ersetzt keine ProjectReference und erweitert nicht die oeffentliche API.

## Aktuelle Komponenten

|Bereich|Verantwortung|
|---|---|
|`Backend`|`IGraphicsBackend` als backend-neutraler Laufzeit-Contract; `IGraphicsBackendServices`, `GraphicsBackendContext` und `GraphicsBackendResolver` fuer die settings-basierte Backend-Auswahl und -Erstellung|
|`Config`|Backend-neutrale Graphics-Konfiguration wie VSync|
|`Settings`|Backend-Auswahl und API-spezifische Einstellungen|
|`Data`|`GraphicsSurfaceInfo`, `GraphicsNativeWindowHandle`, `GraphicsExtent`, `GraphicsFrame` und `Vertex`|
|`Vulkan`|Vulkan-Instanz, Surface, Device, Swapchain, Commands, Synchronisation, Pipeline, Szene und Frame-Presentation|

Die Assembly referenziert Silk.NET-Pakete fuer Vulkan, OpenGL und Direct3D 12. Der aktuell ausfuehrbare Backend-Pfad ist ausschliesslich Vulkan; Paket- und Settings-Vorbereitung stellen noch keine OpenGL- oder Direct3D-12-Implementierung dar.

## Backend-Erzeugung

Die Backend-Auswahl und -Erstellung erfolgt ueber eine dreistufige Infrastrukturkette, die in `TKingEngine.Infrastructure.Graphics.Backend` angesiedelt ist:

```text
IGraphicsBackendServices.CreateResolver(surface, config, logger)
    -> new GraphicsBackendContext(surface, config)
    -> new GraphicsBackendResolver(logger, context)

IGraphicsBackendResolver.Resolve(settings)
    -> settings switch:
           VulkanSettings -> new VulkanBackend(surface, config, settings, logger)
    -> IGraphicsBackend
```

**Verantwortlichkeiten:**

| Komponente | Verantwortung |
|---|---|
| `IGraphicsBackendServices` / `GraphicsBackendServices` | Erstellt Resolver-Instanzen; baut `GraphicsBackendContext` aus den uebergebenen Laufzeit-Abhaengigkeiten zusammen |
| `GraphicsBackendContext` | Buendelt `PresentationDescription` und `GraphicsConfig` als Konstruktionskontext fuer den Resolver |
| `IGraphicsBackendResolver` / `GraphicsBackendResolver` | Waehlt anhand des konkreten `GraphicsSettings`-Typs das passende Backend und erzeugt es |
| `IGraphicsBackend` | Backend-neutraler Laufzeit-Contract; implementiert von konkreten Backends wie `VulkanBackend` |

`IGraphicsBackendServices` wird in `ServiceRegistration` als Service registriert und in `GraphicsModule.Wire` bezogen. Die eigentliche Backend-Instanz entsteht in `GraphicsModule.Activate`.

Nicht unterstuetzte `GraphicsSettings`-Typen fuehren im Resolver zu einer `NotSupportedException`.

## Window-Grenze

Nur `GraphicsModule` kennt das `WindowModule`. Es projiziert den nativen Window-Kontext in neutrale Graphics-Daten:

```text
WindowModule
    |
    | IWindowContext + aktuelle Fenstergroesse
    v
GraphicsModule
    |
    | GraphicsSurfaceInfo
    v
GraphicsManager
    |
    v
TKingEngine.Graphics
```

`GraphicsNativeWindowHandle` transportiert die plattformspezifischen Handle-Werte als Daten. Dadurch muss `TKingEngine.Graphics` weder Window-Vertraege noch eine konkrete Window-Implementierung referenzieren.

## Frame-Pipeline

```mermaid
flowchart LR
    Window[Window Render Callback] --> Loop[EngineLoop]
    Loop -->|FrameContext| Renderer[RendererManager]
    Renderer -->|GraphicsFrame| Graphics[GraphicsManager]
    Graphics -->|RenderFrame| Backend[IGraphicsBackend]
    Backend --> Vulkan[VulkanContext]
    Vulkan --> Present[Swapchain Present]
```

`RendererManager` ist der Adapter zwischen dem internen `FrameContext` und dem neutralen `GraphicsFrame`. `GraphicsManager` besitzt das Backend, prueft dessen Initialisierungszustand und leitet Frames weiter.

## Resize-Pipeline

Graphics verarbeitet Resizes nicht ueber den Engine-EventBus. `EngineLoop` schreibt die aktuelle Window-Breite und -Hoehe in jeden `FrameContext`. Daraus entsteht folgende Kette:

```text
FrameContext.Width / Height
    -> RendererManager
    -> GraphicsFrame.Extent
    -> GraphicsManager
    -> IGraphicsBackend.Resize
    -> VulkanSwapchainManager.OnSwapchainInvalidated
```

Der Swapchain-Manager speichert die neue Extent, setzt atomar einen Dirty-Status und verschiebt die Neuerstellung auf die naechste sichere Frame-Grenze. Eine leere Extent markiert den minimierten Zustand und unterdrueckt Rendering bis wieder eine gueltige Groesse eintrifft. `VK_ERROR_OUT_OF_DATE_KHR` und `VK_SUBOPTIMAL_KHR` invalidieren die Swapchain ebenfalls.

## Lifecycle und Ownership

|Phase|Owner|Aktion|
|---|---|---|
|Composition|`EngineBootstrap`|Registriert `IGraphicsBackendServices` im Service-Registry; registriert Graphics-/Renderer-Module|
|Build|`GraphicsModule`|Erzeugt `GraphicsManager` und `GraphicsFacade`|
|Wire|`GraphicsModule`|Bezieht Window-Kontext und Window-Facade|
|Activate|`GraphicsModule`|Projiziert und bindet `GraphicsSurfaceInfo`; erzeugt noch keine GPU-Ressourcen|
|Runtime|`GraphicsModule`|Registriert `GraphicsManager` als `IInitializable`|
|Initialize|`GraphicsManager`|Initialisiert Backend und Vulkan-Ressourcengraph|
|Render|`RendererManager`|Uebersetzt und uebergibt den aktuellen Frame|
|Dispose|`GraphicsModule`|Entsorgt Manager, Backend und Vulkan-Ressourcen|

`GraphicsModule` besitzt den Graphics-Manager und damit transitiv das Backend. `RendererModule` greift nur ueber `IGraphicsFrameSink` auf den Manager zu und uebernimmt keine Graphics-Lifetime.

## Public API

Die oeffentliche Schnittstelle `TKingEngine.API.Graphics.IGraphics` exponiert derzeit ausschliesslich:

```text
BackendName
IsInitialized
```

`GraphicsFacade` projiziert diese Daten aus dem internen Manager. Spiele erhalten die Facade ueber `IGameServices.Graphics`; Low-Level-Backends und native Handles bleiben intern.

## Funktionaler Referenzpfad

Der aktuelle Vulkan-Pfad rendert ein eingebettetes Triangle-Shaderpaar und eine Triangle-Szene. Die SPIR-V-Dateien liegen als Embedded Resources in `TKingEngine.Graphics` und werden durch `VulkanContext` geladen. Dieser Pfad dient als End-to-End-Nachweis fuer Composition, Initialisierung, Frame-Uebergabe, Swapchain und Presentation.

## Legacy

Die Dokumente unter `Architecture/Engine/Schichten/Infrastructure/Graphics/` beschreiben den abgeloesten Architecture-4.x-Stand. Sie bleiben als historische Referenz erhalten, sind aber keine Beschreibung des aktiven Graphics-Systems.

## Relevante Source-Pfade

```text
TKingEngine.Graphics/
TKingEngine.Modules/Graphics/
TKingEngine.Root/Engine/Modules/GraphicsModule.cs
TKingEngine.Root/Engine/Modules/RendererModule.cs
TKingEngine.Core/Loop/EngineLoop.cs
TKingEngine.API/Graphics/IGraphics.cs
```
