---
Datum: 07.09.2026
Siehe auch:
  - "[[Graphics Layer (WIP)]]"
  - "[[RendererModule]]"
  - "[[WindowModule]]"
  - "[[Engine Module Lifecycle]]"
Tags:
  - Documentation
  - Module
  - Module
  - Graphics
  - TKE
Architektur: "5.0"
---

# GraphicsModule

`TKingEngine.Modules.Graphics.GraphicsModule` ist die Modul- und Lifetime-Grenze des Graphics-Subsystems. Es konsumiert Window- und Shader-Serviceverträge, erzeugt Graphics-Manager und Facade und besitzt die Lifetime des ausgewählten Graphics-Backends.

## Verantwortung

Das Modul ist verantwortlich fuer:

- Erzeugung von `GraphicsManager` und `GraphicsFacade`.
- Aufloesung von `WindowModule` waehrend `Wire`.
- Projektion nativer Window-Handles in `GraphicsNativeWindowHandle`.
- Bindung der initialen `GraphicsSurfaceInfo`.
- Registrierung des `GraphicsManager` fuer die Runtime-Initialisierung.
- Entsorgung des Graphics-Managers und des transitiv besessenen Backends.

Das Modul ist nicht verantwortlich fuer:

- per-frame Render-Registrierung; diese gehoert zu `RendererModule`.
- Vulkan-spezifische API-Aufrufe.
- Ownership oder Entsorgung des `WindowModule`.
- Resize-Kommunikation ueber den EventBus.

## Abhaengigkeiten

```mermaid
flowchart LR
    Window[WindowModule] -->|IGraphicsWindowContract| GraphicsModule
    BackendServices[IGraphicsBackendServices] --> GraphicsModule
    GraphicsModule --> Manager[GraphicsManager]
    GraphicsModule --> Facade[GraphicsFacade]
    Manager --> Backend[IGraphicsBackend]
```

`IGraphicsBackendServices`, `GraphicsSettings` und `GraphicsConfig` werden benötigt, um das Backend in `Activate` aufzulösen. `IGraphicsBackendServices` und Threading werden über `IServiceContext` bezogen; der Window-Contract und der Shader-Source-Contract kommen getrennt aus `IModuleContext`.

## Lifecycle

|Phase|Verhalten|
|---|---|
|`Build`|Erzeugt `GraphicsManager` und `GraphicsFacade`.|
|`Config`|Bestaetigt die bereits im Konstruktor gelieferte Konfiguration.|
|`Wire`|Bezieht `IGraphicsWindowContract` und `IShaderBinarySource` über `IModuleContext`, Backend- und Threading-Dienste über `IServiceContext`.|
|`Validate`|Prueft Manager, Facade und Window-Abhaengigkeiten.|
|`Activate`|Liest native Handles und initiale Window-Groesse, erstellt `GraphicsSurfaceInfo` und ruft `AttachSurface` auf.|
|`Runtime`|Registriert `GraphicsManager` ueber `RegisterInitializable`.|
|`Dispose`|Entsorgt den Manager und leert die eigenen Referenzen.|

`AttachSurface` erzeugt das konfigurierte Backend, allokiert aber noch keine GPU-Ressourcen. Diese entstehen erst durch `GraphicsManager.Initialize`, nachdem der Manager in den `EngineLifecycle` registriert wurde.

## Exponierte Daten

`GraphicsModule.Graphics` liefert die oeffentliche `IGraphics`-Facade. `EngineBootstrap` uebergibt diese Facade an `GameServices`, sodass ein Spiel Backend-Name und Initialisierungszustand abfragen kann, ohne Zugriff auf interne Manager oder native Ressourcen zu erhalten.

## Ownership

```text
EngineOrchestrator
    owns module lifetime
        -> GraphicsModule
             owns GraphicsManager
                 owns IGraphicsBackend
                     owns VulkanContext and GPU resources
```

`RendererModule` bezieht lediglich den `IGraphicsFrameSink` des Managers. Access bedeutet hier ausdruecklich nicht Ownership.

## Source

```text
TKingEngine.Root/Engine/Modules/GraphicsModule.cs
TKingEngine.Modules/Graphics/Manager/GraphicsManager.cs
TKingEngine.Modules/Graphics/Facade/GraphicsFacade.cs
```
