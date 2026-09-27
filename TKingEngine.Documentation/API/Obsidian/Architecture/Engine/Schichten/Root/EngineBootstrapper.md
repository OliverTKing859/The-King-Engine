---
Datum: 27.07.2026
Aktualisiert: 07.09.2026
Siehe auch:
  - "[[EngineOrchestrator]]"
  - "[[GraphicsModule]]"
  - "[[RendererModule]]"
  - "[[WindowModule]]"
  - "[[Engine Module Lifecycle]]"
Tags:
  - Documentation
  - Root
  - Bootstrapper
  - TKE
Architektur: "5.0"
---

# Engine Root und Bootstrapping

`EngineBootstrap` ist die Composition Root der Engine. Gemeinsam mit der oeffentlichen `TKingEngine`-Huelle bestimmt er, welche Komponenten existieren, in welcher Reihenfolge Module aufgebaut werden und wie der vorbereitete Modulgraph an den `EngineLoop` uebergeben wird.

## Aktuelle Modulreihenfolge

```text
1. WindowModule
2. InputModule
3. CursorModule
4. GraphicsModule
5. RendererModule
```

Die Reihenfolge ist deterministisch und im Bootstrapper explizit definiert. Sie ermoeglicht insbesondere folgende Abhaengigkeiten:

```text
Window -> Input
Window + Input -> Cursor
Window -> Graphics
Graphics -> Renderer
```

## Composition-Ablauf

```mermaid
flowchart TD
    Start[TKingEngine.Start] --> Bootstrap[EngineBootstrap.Build]
    Bootstrap --> Register[Module registrieren]
    Register --> Build[Build]
    Build --> Config[Config]
    Config --> Services[Platform-Services registrieren]
    Services --> Wire[Wire]
    Wire --> Validate[Validate]
    Validate --> Runtime[EngineContext und EngineLoop erstellen]
    Runtime --> Hooks[Window-Hooks binden]
    Hooks --> Engine[TKingEngine zurueckgeben]
    Engine --> Run[EngineLoop.Run]
```

Der Bootstrapper registriert in der `ServiceRegistry` ausschliesslich die aktuell servicebasierten Plattform-Backends:

```text
IWindowBackendServices
IInputBackendServices
ICursorBackendServices
```

Graphics verwendet keinen globalen Backend-Service und keinen Resolver. `EngineBootstrap` injiziert eine `GraphicsBackendFactory` direkt in `GraphicsModule`; die Factory erzeugt anhand von Settings, Konfiguration und neutraler Surface-Beschreibung das konkrete Backend.

## Window-Loaded-Uebergang

Der Bootstrapper bindet vor dem Start des Loops einen einmaligen Handler an `window.Facade.Loaded`:

```text
Window Loaded
    -> RunActivatePhase
    -> RuntimeRegistry erzeugen
    -> RunRuntimePhase
    -> GameServices laden
    -> Game-Lifecycle-Vertraege registrieren
```

Danach initialisiert `EngineLoop.OnLoad` alle zuvor registrierten `IInitializable`-Systeme. Fuer Graphics bedeutet dies:

```text
GraphicsModule.Activate
    -> GraphicsSurfaceInfo binden

GraphicsModule.Runtime
    -> GraphicsManager registrieren

EngineLifecycle.InitializeAll
    -> GraphicsManager.Initialize
    -> VulkanBackend.Initialize
```

Damit wird die Surface erst nach Bereitstellung des nativen Fensters gebunden und die eigentliche GPU-Allokation kontrolliert durch den Runtime-Lifecycle ausgeloest.

## Frame-Verdrahtung

`RendererModule.Runtime` registriert `RendererManager` im Render-Hook. Der Bootstrapper selbst rendert keine Frames.

```text
EngineLoop
    -> FrameContext
    -> RendererManager
    -> GraphicsFrame
    -> GraphicsManager
    -> IGraphicsBackend
```

## GameServices

Nach Aktivierung und Runtime-Registrierung erstellt `BuildGameContext` die kontrollierte Service-Projektion fuer das Spiel:

```text
ILogger
IInput
ICursor
IGraphics
ITime
```

`IGraphics` ist die oeffentliche Facade aus `GraphicsModule`; interne Manager, native Handles und Backend-Typen werden nicht exponiert.

## Shutdown

`EngineBootstrap` registriert `EngineOrchestrator.RunDisposePhase` am Window-Close-Event. Die Module werden in umgekehrter Registrierungsreihenfolge entsorgt:

```text
RendererModule
    -> GraphicsModule
    -> CursorModule
    -> InputModule
    -> WindowModule
```

Der spaeter durch `EngineLoop.Run` registrierte Close-Handler ruft anschliessend `EngineLifecycle.DisposeAll` fuer explizit registrierte Runtime-Disposables auf. Manager- und Backend-Ownership verbleibt bei den Modulen; deshalb entsorgt `GraphicsModule` die Vulkan-Ressourcen vor dem Window-Modul.

## Verantwortungsgrenze

`EngineBootstrap` ist verantwortlich fuer:

- Erzeugung und Registrierung des Modulgraphen.
- Ausfuehrung der Pre-Runtime-Phasen.
- Registrierung der Plattform-Backend-Services.
- Erzeugung von Context, Loop und Runtime-Registries.
- Bindung der einmaligen Loaded- und Close-Uebergaenge.
- Aufbau der kontrollierten `GameServices`-Projektion.

`EngineBootstrap` ist nicht verantwortlich fuer:

- konkrete Backend- oder Render-Befehle.
- per-frame Tick- oder Render-Ausfuehrung.
- Ownership der internen Modulressourcen.
- Auswahl von Vulkan-Geraeten, Swapchains oder Pipelines.

## Source

```text
TKingEngine.Root/Engine/EngineBootstrap.cs
TKingEngine.Root/Engine/TKingEngine.cs
TKingEngine.Core/Orchestrator/EngineOrchestrator.cs
TKingEngine.Core/Loop/EngineLoop.cs
```
