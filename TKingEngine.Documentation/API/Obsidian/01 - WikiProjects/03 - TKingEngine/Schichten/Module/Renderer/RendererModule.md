---
Datum: 27.07.2026
Aktualisiert: 07.09.2026
Siehe auch:
  - "[[Graphics Layer (WIP)]]"
  - "[[GraphicsModule]]"
  - "[[Engine Module Lifecycle]]"
  - "[[RuntimeRegistry]]"
Tags:
  - Documentation
  - Module
  - Module
  - Renderer
  - TKE
Architektur: "5.0"
---

# RendererModule

`TKingEngine.Modules.Renderer.RendererModule` bindet die Frame-Übergabe an den Render-Hook des Engine-Lifecycles. Es besitzt den `RendererManager` und deklariert Graphics-, Mesh-, Shader-, Texture- und Asset-Serviceverträge als Dependencies, kennt aber weder das konkrete Graphics-Backend noch das Window-System.

## Verantwortung

Das Modul ist verantwortlich fuer:

- Erzeugung des `RendererManager`.
- Verbindung des Managers mit dem neutralen `IGraphicsFrameSink` aus `GraphicsModule`.
- Registrierung des Managers als `IRenderable`.
- Entsorgung des eigenen Managers.

Das Modul ist nicht verantwortlich fuer:

- Backend-Auswahl oder Backend-Initialisierung.
- Graphics-Surface, native Window-Handles oder Window-Events.
- Swapchain-, Pipeline-, Shader-, Mesh- oder Texture-Lifetime.
- Entsorgung von `GraphicsModule` oder `GraphicsManager`.

## Beziehungen

```mermaid
flowchart LR
    Loop[EngineLoop] -->|FrameContext| Renderer[RendererManager]
    Renderer -->|GraphicsFrame| Sink[IGraphicsFrameSink]
    Sink --> Graphics[GraphicsManager]
    Graphics --> Backend[IGraphicsBackend]
```

Der `RendererManager` adaptiert `TKingEngine.Internal.Core.Frame.FrameContext` zu `TKingEngine.Graphics.Data.GraphicsFrame`. Dabei werden Frame-ID, Delta-Time, Interpolationswert sowie Breite und Hoehe uebernommen.

## Lifecycle

|Phase|Verhalten|
|---|---|
|`Build`|Erzeugt `RendererManager`.|
|`Config`|Keine Renderer-spezifische Konfiguration erforderlich.|
|`Wire`|Bezieht `GraphicsModule` und bindet dessen Manager als `IGraphicsFrameSink`.|
|`Validate`|Prueft, ob der Manager erzeugt wurde. `Attach` verhindert eine zweite Sink-Bindung.|
|`Activate`|Keine GPU-Aktivierung; diese gehoert zu Graphics.|
|`Runtime`|Registriert den Manager ueber `IRuntimeRegistry.RegisterRender`.|
|`Dispose`|Entsorgt den Renderer-Manager und entfernt dessen Frame-Sink-Referenz.|

## Modulreihenfolge

`RendererModule` wird unmittelbar nach `GraphicsModule` registriert. Dadurch ist der Graphics-Frame-Sink waehrend `Wire` verfuegbar. Beim Shutdown wird die Reihenfolge umgekehrt: Renderer wird vor Graphics entsorgt.

```text
Aufbau:  GraphicsModule -> RendererModule
Abbau:   RendererModule -> GraphicsModule
```

## Fehlerverhalten

- Ein zweiter Aufruf von `RendererManager.Attach` fuehrt zu `InvalidOperationException`.
- Ein Render-Aufruf ohne gebundenen Frame-Sink fuehrt zu `InvalidOperationException`.
- Ein Aufruf nach Disposal fuehrt zu `ObjectDisposedException`.

## Source

```text
TKingEngine.Root/Engine/Modules/RendererModule.cs
TKingEngine.Modules/Graphics/Manager/RendererManager.cs
TKingEngine.Modules/Graphics/Manager/IGraphicsFrameSink.cs
```
