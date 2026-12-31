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

`TKingEngine.Graphics` ist die fundamentale, backend-neutrale Graphics-Schicht der TKingEngine. Sie enthaelt Graphics-Daten, -Vertraege und Ressourcenabstraktionen. Konkrete GPU-API-Implementierungen liegen in `TKingEngine.Infrastructure`. Engine-Lifecycle, Window-Orchestrierung und die oeffentliche Facade liegen bewusst ausserhalb dieser Assembly.

## Assembly-Grenze

`TKingEngine.Graphics` besitzt ausschliesslich ProjectReferences auf:

```text
TKingEngine.Internal
TKingEngine.Mathematics
```

Insbesondere besitzt die Assembly keine Abhaengigkeit auf:

```text
TKingEngine.Infrastructure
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
|`Backend`|Backend-neutrale Graphics-Daten; konkrete Backend-Services, Resolver und Runtime-Contracts liegen in `TKingEngine.Infrastructure`|
|`Config`|Backend-neutrale Graphics-Konfiguration wie VSync|
|`Settings`|Neutrale Provider-Auswahl; konkrete API-Einstellungen liegen in Infrastructure|
|`Data`|`GraphicsSurfaceInfo`, `GraphicsNativeWindowHandle`, `GraphicsExtent`, `GraphicsFrame` und `Vertex`|
|`Presentation`, `Commands`, `Resources`|Backend-neutrale Presenter-, Kommando- und Ressourcenabstraktionen|

Externe Pakete wie Silk.NET liegen ausschliesslich in `TKingEngine.Infrastructure`. Der aktuell implementierte Grafikpfad verwendet Vulkan; weitere Provider sind erst verfuegbar, wenn eine konkrete Infrastructure-Integration vorhanden ist.

## Backend-Erzeugung

Die Backend-Auswahl und -Erstellung erfolgt in `TKingEngine.Infrastructure.Graphics.Backend`. Root transportiert nur die neutrale Provider-Auswahl aus `TKingEngine.Internal.Graphics.Settings.GraphicsSettings`. Konkrete Settings wie `VulkanSettings` werden ausschliesslich innerhalb der zugehoerigen Integration erzeugt und verwendet.

```text
IGraphicsBackendServices.CreateResolver(surface, config, logger)
    -> new GraphicsBackendContext(surface, config)
    -> new GraphicsBackendResolver(logger, context)

IGraphicsBackendResolver.Resolve(providerSelection)
    -> providerSelection.Provider switch:
           "Vulkan" -> new VulkanBackend(surface, config, new VulkanSettings(), logger)
    -> IGraphicsBackend
```

**Verantwortlichkeiten:**

| Komponente | Verantwortung |
|---|---|
| `IGraphicsBackendServices` / `GraphicsBackendServices` | Infrastructure-Service; erstellt Resolver-Instanzen und den Konstruktionskontext |
| `GraphicsBackendContext` | Infrastructure-Kontext aus `PresentationDescription` und `GraphicsConfig` |
| `IGraphicsBackendResolver` / `GraphicsBackendResolver` | Infrastructure-Resolver; waehlt anhand einer neutralen Provider-ID das konkrete Backend |
| `IGraphicsBackend` | Interner Infrastructure-Runtime-Contract fuer konkrete Backends wie `VulkanBackend` |

`IGraphicsBackendServices` wird in `ServiceRegistration` als Service registriert und in `GraphicsModule.Wire` bezogen. Die eigentliche Backend-Instanz entsteht in `GraphicsModule.Activate`.

Nicht unterstuetzte Provider-IDs fuehren im Resolver zu einer `NotSupportedException`.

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

Die oeffentliche Schnittstelle `TKingEngine.API.Module.Graphics.IGraphics` exponiert derzeit ausschliesslich:

```text
BackendName
IsInitialized
```

`GraphicsFacade` projiziert diese Daten aus dem internen Manager. Spiele erhalten die Facade ueber `IGameContext.Graphics`; Low-Level-Backends und native Handles bleiben intern.

## Funktionaler Referenzpfad

Der aktuelle Vulkan-Pfad rendert ein eingebettetes Triangle-Shaderpaar und eine Triangle-Szene. Die Vulkan-Implementierung und ihre Embedded Resources liegen innerhalb der Infrastructure-Integrationsgrenze und werden durch `VulkanContext` geladen. Dieser Pfad dient als End-to-End-Nachweis fuer Composition, Initialisierung, Frame-Uebergabe, Swapchain und Presentation.

## Legacy

Die Dokumente unter `Architecture/Engine/Schichten/Infrastructure/Graphics/` beschreiben historische Implementierungen. Der aktive Vulkan-Pfad liegt unter `TKingEngine.Infrastructure/Graphics/Integration/Vulkan`; `TKingEngine.Graphics` bleibt backend-neutral.

## Relevante Source-Pfade

```text
TKingEngine.Graphics/
TKingEngine.Infrastructure/Graphics/Integration/Vulkan/
TKingEngine.Modules/Graphics/
TKingEngine.Modules/Graphics/GraphicsModule.cs
TKingEngine.Modules/Renderer/RendererModule.cs
TKingEngine.Core/Loop/EngineLoop.cs
TKingEngine.API/Module/Graphics/IGraphics.cs
```
