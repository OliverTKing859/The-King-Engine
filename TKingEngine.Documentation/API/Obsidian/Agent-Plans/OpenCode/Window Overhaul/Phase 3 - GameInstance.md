# TKingEngine Phase 3 - GameInstance

## Zweck und Abgrenzung

Phase 3 führt die Identität und Verwaltung eigenständiger Game-Runtimes innerhalb eines Engine-Prozesses ein. Eine `GameInstance` ist nicht die Engine und ein `Window.Close()` ist nicht gleichbedeutend mit Engine-Shutdown.

Die dynamische Modulauflösung, ein vollständig gemeinsamer Multi-Instance-EngineLoop, Headless-Composition ohne Window und die Multithreading-Ausführung werden nicht vorweggenommen. Die Phase schafft dafür die Ownership- und Lifecycle-Grenzen.

## 1. Ist-Zustand vor Phase 3

`EngineBootstrap.Build(IGame)` erzeugte bisher für jeden Build einen vollständigen Orchestrator mit eigenem Modul-/Service-/Runtime-Kontext. Der Build enthielt jeweils:

- `WindowModule` mit eigener `WindowRegistry`, derzeit mit einer Legacy-Window-ID
- `InputModule`, `CursorModule`, `CameraModule`, `TimeModule`
- `GraphicsModule`, `RendererModule`, `AssetsModule`, `MeshModule`, `TextureModule`, `ShaderModule`, `MaterialModule`
- einen `EngineContext`
- einen `EngineLoop`
- einen `GameContext`
- einen `GameLifecycleAdapter`

`TKingEngine` hielt dagegen nur einen `EngineLoop`. `TKingEngine.Start` nahm ein einzelnes `IGame` entgegen und startete unmittelbar diesen Loop.

### Gefundene Single-Instance-Annahmen

| Annahme | Fundstelle | Bewertung |
| --- | --- | --- |
| Eine öffentliche Start-Route nimmt genau ein Game | `TKingEngine.Start(IGame)` | bleibt als Convenience-API erhalten |
| Eine Engine besitzt genau einen Loop | `TKingEngine.loop`, `EngineLoop` | Legacy-Pfad; Multi-Loop-Orchestrierung bleibt offen |
| GameContext enthält ein Window | `IGameContext.Window` | bestehender Legacy-/GameContext-Vertrag; Window ist jetzt eine konkrete Instanz |
| Input, Cursor und Graphics werden einmal pro Modul gebaut | Root-Module | pro Game-Build getrennt, aber noch nicht dynamisch capability-basiert |
| GameContext enthält alle Module als Pflichtzugänge | `IGameContext`, Root `GameContext` | verbleibende Vollausstattungsannahme, später capability-basiert zu ersetzen |
| Aktivierung hängt am `Loaded` des Legacy-Windows | `EngineBootstrap` | pro Runtime-Build, aber nicht allgemeiner GameInstance-Lifecycle |
| Resize-/Runtime-Events verwenden einen Build-lokalen EventBus | `EngineContext`/`EventBus` | ermöglicht zunächst Instance-Isolation |
| `WindowId` beginnt je WindowRegistry bei 1 | `WindowRegistry` | innerhalb der Instance eindeutig; für engineweite Events muss später Scope/Routing explizit werden |

Es gibt keine persistierenden TKE-Modul-Singletons. Statische Felder sind überwiegend Logging-Konstanten. Die neuen Instance-Registries sind normale, enginebezogene Objektinstanzen.

## 2. Implementiertes Modell

Die Engine besitzt jetzt mehrere GameInstance-Handles:

```text
TKingEngine
├── Engine logger/config
├── GameInstanceRegistry
│   ├── GameInstance A
│   │   └── eigener Build-/Modul-/Loop-Graph
│   └── GameInstance B
│       └── eigener Build-/Modul-/Loop-Graph
```

Neue Bausteine:

- `GameInstanceId` in `TKingEngine.API.Core.Game`
- `IGameContext.GameInstanceId` für die eindeutige Zuordnung aus Game-Code
- `GameConfig` in `TKingEngine.API.Core.Game`, immutable und pro `GameInstance`
- öffentliche `GameInstance`-Runtime-Hülle in `TKingEngine.Root.Engine.Game`
- interne `GameInstanceRegistry` in `TKingEngine.Root.Engine.Game`
- `TKingEngine.GameInstances`
- `TKingEngine.CreateGameInstance(IGame)`
- `TKingEngine.Run(GameInstanceId)`
- `TKingEngine.Shutdown()`
- `EngineLoop.Close()` für das gezielte Beenden des zugehörigen Runtime-Loops

Die Instance-Hülle besitzt das zugeordnete `IGame`, die `GameInstanceId` und die Runtime-Operationen `Run`, `Close` und `Dispose`. Die konkrete GameContext-/Adapter-Komposition bleibt im bestehenden Bootstrap-Closure, wird aber pro Instance-Build erzeugt.

`GameInstanceId` und `WindowId` sind getrennte Identitäten. Die WindowRegistry einer Instance ordnet ihre Windows weiterhin über `WindowId` zu. Ein Window-Event muss deshalb zunächst über den Instance-lokalen EventBus interpretiert werden; ein späterer engineweiter Eventkanal muss entweder beide Scopes transportieren oder über eine explizite Window-to-Instance-Registry routen.

## 3. Ownership-Matrix

| System/Objekt | Engine | GameInstance | Window | Shared | Entscheidung |
| --- | --- | --- | --- | --- | --- |
| Logger | besitzt Provider | verwendet | verwendet | kann intern thread-safe sein | Engine-owned, weil alle Instances denselben Logging-Vertrag nutzen können |
| `EngineConfig` | besitzt | erhält Konfigurationssicht | erhält Window-Konfiguration | immutable Teile teilbar | Config ist keine Game-State-Ressource |
| `GameInstance` | besitzt Registry-Eintrag | besitzt Runtime-Identität | | | Engine verwaltet, Instance lebt eigenständig |
| `IGame` | | besitzt | | | Game-spezifische Logik |
| `GameContext` | | besitzt logisch | referenziert ggf. | | wird pro Game-Runtime aufgebaut |
| `GameLifecycleAdapter` | | besitzt | | | Adapter bindet genau ein Game an genau eine Instance-Runtime |
| `EngineContext` | | besitzt Runtime-Sicht | | | aktuelle Implementierung pro Build; zukünftige Aufteilung erforderlich |
| Time | | besitzt Simulationszeit | | Clock-Basis ggf. Shared | Fixed-Step darf nicht zwischen Instances geteilt werden |
| WindowRegistry | | besitzt Instance-Window | | | Registry-Scope ist die Runtime-Komposition |
| WindowInstance | | ordnet zu | besitzt konkrete Ressource | | Window-State/Backend bleiben Window-local |
| Input State | | besitzt logischen Input-Kontext | native Quelle windowbezogen | | Current InputModule ist noch Legacy-Window-gebunden |
| Cursor | | besitzt logische Zuordnung | native Cursor-/Capture-Ressource | | Cursor kann pro Window unterschiedlich sein |
| Camera | | besitzt | | | Kamera-/View-State ist Runtime-State |
| Renderer | | besitzt Renderqueue/Runtime-Bindings | nutzt Presentation-Ziel | Device-/Pipeline-Teile ggf. Shared | nicht pauschal global teilen |
| Graphics Device | | nutzt/besitzt Binding-Sicht | Surface ist Window-local | Device kann später Shared sein | Dispose darf fremde Instance-Ressourcen nicht zerstören |
| Shader CPU-Daten | | nutzt | | kann Shared sein | immutable Source/Compiled Cache ist ein Kandidat |
| Texture/Mesh/Material GPU-Ressourcen | | typischerweise besitzt | Surface-/Device-Bezug | nur mit explizitem Device-Vertrag | nicht automatisch Shared |
| Assets | | Registry-/Usage-Sicht | | Loader/immutable Cache ggf. Shared | Ownership hängt von Cache- und Upload-Lifetime ab |
| World | | besitzt | | | vollständige Simulation-Isolation |
| EngineLifecycle | besitzt globalen Engine-Scope | eigene Runtime-Lifecycle-Liste | Window callbacks liefern Signale | | aktuelle EngineLifecycle ist noch Loop-lokal |

Die Matrix unterscheidet Besitz von Nutzung. Eine GameInstance darf einen Shared-Cache verwenden, darf aber nicht dessen globale Lifetime zerstören.

## 4. Scope-Modell

### Engine Scope

- Logger und globale Konfiguration
- Composition-/Bootstrap-Verantwortung
- `GameInstanceRegistry`
- Engine-Shutdown
- später: globaler Scheduler/Jobs und bewusst definierte Shared-Caches

Engine-Scope enthält keinen World-, Input-, Camera- oder Game-State.

### GameInstance Scope

- `GameInstanceId`
- `IGame`
- GameContext und GameLifecycleAdapter
- eigener Modul-/Service-/Runtime-Graph des aktuellen Builds
- eigene Time-/Input-/Cursor-/Camera-/Renderer-/World-Sicht
- Zuordnung der Instance zu ihren Windows

### Window Scope

- `WindowId`
- Window State und Extents
- Focus/Minimize/Resize-Zustand
- native Backend-Ressource und InputContext
- Window-Events

### Shared Scope

Shared ist nur zulässig für Ressourcen mit bewusst definiertem Threading-, Mutabilitäts- und Dispose-Vertrag. Logger, immutable Config, CPU-Asset-Quellen und zukünftige Jobs sind Kandidaten. Mutable World-State, Runtime-Registries, Window-Handles und GPU-Bindings sind nicht automatisch Shared.

## 5. GameInstance-Lifecycle

Der aktuelle Instance-Lifecycle ist:

```text
Engine.CreateGameInstance
    -> Build
    -> Config
    -> Service Registration
    -> Wire
    -> Validate
    -> Window Loaded
    -> Activate
    -> Game Initialize
    -> Runtime Registration
    -> Runtime
    -> GameInstance.Close / Dispose
```

`Build` erzeugt für eine neue Instance einen eigenen Modulgraphen. Logger und Config werden aus der Engine referenziert; Modulkontexte, Manager und Runtime-Registrierungen werden nicht zwischen Instances geteilt.

`GameInstance.Close()` schließt den zugeordneten Legacy-Loop bzw. dessen Window. Es zerstört nicht andere GameInstances. `Window.OnClose` ist weiterhin kein globaler Engine-Dispose-Auslöser.

Die bestehende EngineLifecycle-Dispose-Ausführung wird durch den Loop-Close ausgelöst. Die vollständige Trennung von Window-Close, Instance-Close und Scope-Dispose bleibt ein Folgepunkt, weil der aktuelle Loop seine Runtime-Registrierungen noch als eine Sequenz verwaltet.

## 6. Window-zu-GameInstance-Zuordnung

Jede aktuell erzeugte GameInstance erhält ihren eigenen Bootstrap-Graphen und damit eine eigene `WindowModule`-/`WindowRegistry`. Windows werden nicht von einer anderen GameInstance besessen.

```text
GameInstance A (GameInstanceId A)
└── WindowRegistry A
    ├── WindowId A1
    └── WindowId A2

GameInstance B (GameInstanceId B)
└── WindowRegistry B
    └── WindowId B1
```

Der aktuelle Legacy-Bootstrap nutzt pro Instance eine explizite `LegacyWindowId`; es gibt kein `Primary`- oder globales Default-Window. Das ist eine Übergangsreferenz für den bestehenden EngineLoop, keine allgemeine Runtime-Regel.

Ein `WindowResizedEvent` bleibt mit `WindowId` neutral. Da der aktuelle EventBus pro Build/Instance angelegt wird, ist die Window-ID innerhalb dieses Event-Scope ausreichend. Bei Einführung eines engineweiten EventBus muss die Routing-Instanz die GameInstance-Zuordnung hinzufügen oder das Event um eine bewusst begründete `GameInstanceId` erweitern.

## 7. Window-Close, GameInstance-Close, Engine-Shutdown

### `Window.Close()`

Schließt die konkrete Window-Ressource bzw. den zugehörigen Legacy-Loop. Andere Windows und andere GameInstances bleiben bestehen. Ob eine GameInstance ohne Windows headless weiterläuft, ist noch nicht automatisch entschieden; die aktuelle Composition ist weiterhin Window-abhängig.

### `GameInstance.Close()`

Schließt genau diese Instance-Runtime und entfernt sie bei expliziter Registry-Verwaltung. Andere GameInstances werden nicht beendet. Shared-Ressourcen dürfen dabei nicht disposed werden.

### `TKingEngine.Shutdown()`

Fordert das Schließen aller GameInstances an und leert die Engine-Registry. Die Engine-weite Infrastruktur kann danach separat beendet werden. Ein einzelnes Window-Event ruft diesen Pfad nicht auf.

### Letztes Window

Die Entscheidung zwischen headless Weiterlauf, Warten auf ein neues Window oder Instance-Close bleibt offen. Für die bestehende Architektur ist headless fachlich sinnvoll, aber technisch noch nicht erreichbar, weil `EngineBootstrap` Window, Input, Cursor und Graphics derzeit als Pflichtgraph verdrahtet.

## 8. EngineLoop

Phase 3 führt keinen finalen Multi-Game-Loop ein. Der aktuelle Zustand ist:

- jede GameInstance erhält einen eigenen `EngineLoop` aus ihrem Bootstrap-Graphen,
- `Run(GameInstanceId)` kann eine konkrete Runtime auswählen,
- `GameInstance.Run()` delegiert an ihren Loop,
- `TKingEngine.Run()` bleibt die Kompatibilitätsroute für die erste Runtime,
- parallele Loop-Ausführung und Threading sind nicht implementiert.

Diese Struktur trennt bereits die Runtime-Lifetime und Registries. Vor dem Multithreading-/Loop-Ausbau müssen Message-Pump, Update-Scheduling, Fixed-Step, Render-Zuordnung und headless Ticks als explizite Engine-/Instance-Verträge definiert werden.

## 9. Events und EventBus

Der aktuelle `EventBus` wird pro Bootstrap-Graph erzeugt und dadurch praktisch pro GameInstance isoliert. `WindowResizedEvent` enthält `WindowId`, aber keine `WindowInstance`, kein Backend und keine Graphics-Referenz.

Vorläufige Zuordnung:

| Event-Scope | Beispiel | Routing |
| --- | --- | --- |
| Engine | Engine shutdown, globale Scheduler-/Logging-Ereignisse | Engine-owned channel, noch nicht vollständig modelliert |
| GameInstance | World-/Game-/Time-Ereignisse | Instance-lokaler EventBus |
| Window | Resize, Focus, Close | Window-Event mit `WindowId`, in Instance-Kontext veröffentlicht |

Nicht jedes Event braucht beide IDs. Ein engineweiter Window-Kanal braucht jedoch eine explizite Window-to-Instance-Route.

## 10. Graphics und Ressourcen

Der aktuelle Bootstrap baut Graphics, Mesh, Texture, Shader, Material und Renderer pro Instance-Graph. Das ist für Isolation sicherer als ein globaler mutable Manager, aber noch keine endgültige Shared-Resource-Architektur.

- `GraphicsManager` besitzt aktuell Backend, Device und Presenter seines Graphen.
- `RendererManager` hält eine eigene Renderqueue und Bindings.
- Texture-/Mesh-/Material-Facades sind aktuell graph-lokal.
- Shader-/Asset-CPU-Daten könnten später über Shared-Caches bereitgestellt werden.
- GPU-Ressourcen dürfen nur geteilt werden, wenn Device, Synchronisation und Dispose vertraglich gemeinsam gelöst sind.

Eine Instance darf beim Dispose nur ihre eigenen GPU-Bindings freigeben. Ein Shared Cache benötigt Referenz-/Lease- oder Engine-Lifetime und darf nicht durch GameInstance-Dispose zerstört werden.

## 11. GameContext-Bewertung

Der bestehende `IGameContext` ist weiterhin ein vollständiger Pflichtvertrag mit Logger, Time, Input, Cursor, Window, Camera, Assets, Mesh, Texture, Shader, Material und Renderer. Durch den per-Instance Build ist dieser Zustand nicht mehr engine-global, aber optional ist er noch nicht.

Ziel für den späteren Bootstrapper Overhaul:

```text
Game Requirements
    -> benötigte Capabilities
        -> GameContext-Teilkontexte
```

Ein Game ohne Window/Graphics/Renderer muss dann einen passenden Context erhalten können. Phase 3 bewahrt diese Möglichkeit, indem `GameInstance` nicht selbst konkrete globale Module voraussetzt und die Composition weiterhin über den Bootstrapper erfolgt.

## 12. Tests und Verifikation

Im Repository existiert weiterhin kein separates Testprojekt. Deshalb wurden keine künstlichen Tests hinzugefügt.

Abgedeckte strukturelle Prüfungen:

- getrennte `GameInstanceId` und `WindowId`-Typen
- Engine-Registry kann mehrere `GameInstance`-Objekte halten
- jede neue Instance erhält einen eigenen Bootstrap-/Modul-/Loop-Graphen
- `GameInstance.Close()` adressiert nur die eigene Runtime
- `TKingEngine.Shutdown()` iteriert nur die eigene Instance-Registry
- `Window.Close()` ist nicht an globalen Engine-Shutdown gekoppelt

Native Tests für zwei gleichzeitig sichtbare Fenster, unabhängiges Focus-/Input-Verhalten und tatsächliche parallele Loops benötigen weiterhin eine Plattform-Testumgebung.

## 12a. Config- und Settings-Schicht

### Bereinigung in Phase 3

`CameraInputConfiguration` war zuvor in dieser Kette enthalten:

```text
EngineConfig -> GameContext -> IGameContext -> CyAGame
```

Das war eine Vermischung von Configuration und Runtime Environment. `CameraInputConfiguration` ist kein Runtime-Service und wird nicht von `ICamera` oder einem Engine-Manager benötigt. Deshalb wurde die Property aus `IGameContext` entfernt, aus `GameContext` entfernt und aus `EngineConfig` entfernt. Die aktuelle CyA-Game-Implementierung hält ihre konkrete Kamera-Eingabekonfiguration nun selbst als Game-spezifische Einstellung.

Der öffentliche `CameraInputConfiguration`-Datentyp bleibt bestehen, weil er ein backend-neutrales, immutable Game-Konfigurationsobjekt sein kann. Er wird nur nicht mehr ungefragt in jeden `IGameContext` injiziert.

### Aktuelle Konfigurationsarten

| Typ/Bereich | Aktuelle Bedeutung | Scope | Einordnung |
| --- | --- | --- | --- |
| `EngineConfig` | Root-Kompositionsinput für Backend-/Modulaufbau | Engine-Build, teilweise Instance-Build | Composition Config; derzeit noch gemischt |
| `GraphicsSettings` | Auswahl/Version des Grafikbackends | Engine- oder Device-Scope | Backend Settings, nicht Game API |
| `GraphicsConfig` | technische Grafikoptionen wie VSync | Window-/Graphics-/Device-Composition | Module/Backend Config; Scope muss bei Shared Device entschieden werden |
| `WindowSettings` | Auswahl des Window-Backends | Engine Composition/Window | Backend Settings |
| `WindowConfig` | Titel, Größe, Border, Fullscreen | Window | Window Config |
| `InputSettings` | Auswahl des Input-Backends | Window-/Input-Composition | Backend Settings |
| `InputConfig` | aktivierte Geräte | GameInstance-/Window-Input | Module Config |
| `CursorSettings` | Auswahl des Cursor-Backends | Window | Backend Settings |
| `CameraInputConfiguration` | Game-spezifisches Kamera-Eingabeverhalten | GameInstance/Game | Game Config/Settings-Kandidat |
| Vulkan/OpenGL/Silk.NET Settings | konkrete Backendparameter | Backend/Device/Window | Infrastructure/Graphics Settings, niemals `TKE.API`-GameContext |

### Vorläufige Begriffsdefinition

Es werden bewusst nicht vier parallele Config-/Settings-Hierarchien eingeführt. `GameConfig` ist als konkreter, kleiner Instance-Contract jetzt vorhanden; die übrigen Begriffe werden für die nächste Composition-Phase vorläufig so verwendet:

```text
EngineConfig
    technische Composition-Eingaben für Engine-/Backend-Verfügbarkeit

EngineSettings
    engineweite Laufzeiteinstellungen, nur wenn sie tatsächlich runtime-mutierbar

GameConfig
    unveränderliche Konfiguration einer konkreten GameInstance

GameSettings
    bewusst runtime-veränderbare GameInstance-Einstellungen
```

Die vorhandenen Modultypen bleiben erhalten. `Module Config` beschreibt technische Modulparameter, `Module Settings` beschreibt Backend-/Implementierungswahl. Der Bootstrapper übersetzt künftig Engine-/Game-Eingaben in diese Modulkonfigurationen; die Module sollen nicht die öffentliche Game-API mit `Internal.*`, `Infrastructure.*` oder Silk.NET-Typen belasten.

### Config-Ownership

- Engine-global: Logger-Auswahl, globale Backend-Verfügbarkeit, globale Scheduler-/Job-Optionen und gegebenenfalls ein bewusst geteilter Graphics-Device-Vertrag.
- GameInstance-local: Camera-Input, Input-Mapping/-Verhalten, World-/Gameplay-Optionen und Game-spezifische Rendering-Anforderungen.
- Window-local: Titel, Extent, Fullscreen/Border, DPI-/Surface-Optionen und native Window-Backendwahl.
- Shared: nur immutable Quellen/Caches oder explizit synchronisierte Infrastruktur.

Zwei GameInstances dürfen unterschiedliche GameConfig/GameSettings besitzen. Eine mutable Game-Konfiguration wird nicht aus `EngineConfig` geteilt. Umgekehrt werden Engine-weite immutable oder bewusst synchronisierte Settings nicht künstlich dupliziert.

Die konkrete API ist derzeit:

```csharp
GameInstance instance = engine.CreateGameInstance(game, new GameConfig
{
    CameraInput = new CameraInputConfiguration
    {
        InvertX = true,
        InvertY = false
    }
});
```

`GameInstance.Config` gehört ausschließlich dieser Instance. Die Konfiguration wird nicht in `IGameContext` kopiert; der Runtime-Context bleibt auf aktive Services beschränkt.

Ein Game kann die Konfiguration optional über `IGameConfigurable.Configure(GameConfig)` entgegennehmen. Dieser Hook wird vor `IGame.Initialize` aufgerufen. Damit bleiben Config und Runtime-Context getrennt, während konkrete Game-Logik Einstellungen wie `CameraInput.InvertX` und `CameraInput.InvertY` verwenden kann.

### Lifecycle der Konfiguration

```text
Config/Settings Input
    -> Bootstrap/Composition
    -> Modul Config/Settings
    -> Build/Config/Wire/Validate
    -> Runtime Services
    -> GameContext mit Runtime-Verträgen
```

`IGameContext` bleibt damit ein Runtime-/Game-Environment-Context. Er enthält `GameInstanceId` und aktive Services, aber keine `CameraInputConfiguration` und keine Backend-Settings.

Eine zentrale Config-Registry, ein globaler ConfigManager oder ein generisches Config-Interface wurden bewusst nicht eingeführt. Vor dem Bootstrapper Overhaul werden zunächst Scope, Mutabilität, Validierung und Lifetime der konkreten Daten entschieden.

## 13. Offene Punkte und Risiken

1. Die aktuelle `IGameContext`-API erzwingt weiterhin optionale Grafik-/Window-Systeme.
2. Headless GameInstances sind als Ownership-Ziel definiert, aber im aktuellen Bootstrap noch nicht erzeugbar.
3. `TKingEngine.Run()` und `EngineLoop` sind weiterhin Legacy-Single-Loop-Kompatibilität.
4. Window-Close und vollständiger Instance-Dispose müssen im Lifecycle Overhaul sauber getrennt werden.
5. Ein engineweiter EventBus benötigt explizites Window-to-GameInstance-Routing.
6. Die aktuelle Instance-Erzeugung nutzt den bestehenden vollständigen Bootstrap-Graphen; dynamische Dependency Resolution bleibt Folgephase.
7. Shared Asset-/Shader-/GPU-Ressourcen benötigen vor Einführung eine konkrete Lease-/Dispose-Semantik.
8. Die Engine-Registry entfernt geschlossene Instances derzeit nicht automatisch aufgrund eines Window-Events.

## 14. Übergabe an die nächste Phase

Für Bootstrapper Overhaul und spätere Multithreading-Arbeiten sind jetzt vorbereitet:

- Engine und GameInstance besitzen getrennte Identitäten und Registries.
- Logger und Config können engineweit geteilt werden, ohne Game-State global zu machen.
- Game-Runtime, Modulgraph und Loop entstehen pro GameInstance-Build.
- Windows bleiben über `WindowId` getrennt und werden nicht zu Engine-Singletons.
- Window-Close und Engine-Shutdown sind getrennte Befehle.
- Die bestehende dynamische Composition kann später an `CreateGameInstance` angeschlossen werden.
- Ein headless Instance-Graph ist als Ziel offen, ohne dass das Window-System die Architektur blockiert.

Der aktuelle Grundsatz lautet:

```text
Engine owns GameInstances.
GameInstance owns its Runtime.
Window owns its Window resources.
GameInstanceId != WindowId.
Window.Close() != GameInstance.Close() != Engine.Shutdown().
```
