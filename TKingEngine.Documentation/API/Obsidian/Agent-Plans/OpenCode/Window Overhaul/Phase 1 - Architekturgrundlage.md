# TKingEngine Phase 1 - Architekturgrundlage

## Zweck und Abgrenzung

Dieses Dokument ist die Bestandsaufnahme des aktuellen TKE-Codebestands und die verbindliche Architekturgrundlage für die folgenden Umbauphasen. Es beschreibt ausdrücklich den Ist-Zustand und trennt ihn von Zielentscheidungen.

In dieser Phase wurden keine neuen GameInstance-, Dependency-Resolution-, Multi-Window- oder Threading-Systeme implementiert. Der bestehende Bootstrapper bleibt bewusst unverändert.

## A. Ist-Zustand

### Schichten und Zusammensetzung

Die Projekte bilden grundsätzlich die vorgesehene Richtung:

```text
TKingEngine.Mathematics
        -> TKingEngine.API
        -> TKingEngine.Composition
        -> TKingEngine.Core
        -> TKingEngine.Modules
        -> TKingEngine.Root

TKingEngine.Internal       Verträge zwischen Engine-Assemblies
TKingEngine.Infrastructure Plattform- und Backend-Grenze
TKingEngine.Graphics       Grafikabstraktion und GPU-Backends
```

`TKingEngine.Root` referenziert aktuell alle konkreten Schichten und ist damit die Composition Root. `TKingEngine.Graphics` referenziert nicht `TKingEngine.Infrastructure`; die derzeitige Projektgrenze entspricht damit der Architekturregel.

### Bootstrap-Pfad

`EngineBootstrap.Build(IGame)` in `TKingEngine.Root/Engine/EngineBootstrap.cs`:

1. Erzeugt einen neuen `EngineOrchestrator` samt Modul-, Service- und Runtime-Kontexten.
2. Erzeugt und registriert immer `Window`, `Input`, `Cursor`, `Camera`, `Time`, `Graphics`, `Shader`, `Assets`, `Mesh`, `Texture`, `Material` und `Renderer`.
3. Führt `Build`, `Config`, registriert Backend-Services, danach `Wire` und `Validate` aus.
4. Holt `WindowModule` und `TimeModule` aus dem Modulkontext und baut daraus einen `EngineContext` und einen `EngineLoop`.
5. Hängt Aktivierung, Game-Initialisierung, Runtime-Registrierung und Dispose an das `Loaded`- bzw. `OnClose`-Event desselben Fensters.
6. Baut `GameContext` mit dem vollständigen Pflichtsatz öffentlicher Zugänge auf und übergibt ihn an `IGame.Initialize`.

`TKingEngine.Start` erzeugt pro Aufruf einen Logger, eine Konfiguration und einen Bootstrapper. Es gibt im neuen TKE-Codebestand keinen Engine-Singleton. Die statische Methode ist aber eine globale Einstiegsschnittstelle und erzeugt weiterhin genau eine Engine mit genau einem Game und Fenster pro Aufruf.

### Orchestrator, Kontexte und Registry

`EngineOrchestrator` besitzt die registrierten Modulinstanzen indirekt über `ModuleRegistry`/`ModuleContext`, bewahrt zusätzlich die Reihenfolge in einer Liste und führt die Lifecycle-Methoden sequenziell aus. Die Vorwärtsphasen laufen in Registrierungsreihenfolge, `Dispose` in umgekehrter Reihenfolge.

`ModuleContext` ist ein typbasierter Container. Er kennt weder deklarative Dependencies noch optionales Fehlen von Modulen. `Get<T>` schlägt bei fehlendem Modul sofort fehl; `TryGet` und `Has` existieren, werden für die Bootstrap-Komposition aber nicht als Dependency-Resolution verwendet.

`ServiceContext`/`ServiceRegistry` halten die Backend-Service-Factories getrennt von Modulen. Der Runtime-Pfad wird über `RuntimeRegistry` und `EngineLoopRegistry` in den konkreten `EngineLifecycle` weitergereicht.

### Runtime

`EngineLoop` besitzt ein `IWindow`, einen `EngineContext`, einen `ITimeUpdater` und eine `EngineLifecycle`. Er bindet die Ereignisse `Loaded`, `Updated`, `Rendered`, `OnResize` und `OnClose` genau eines Fensters.

Der aktuelle Codepfad ist:

```text
Run
 -> Window.Run
 -> Loaded: Center, Time.Reset, Lifecycle.InitializeAll
 -> Updated: BeginFrame, PreTick, Tick, FixedTick*, PostTick
 -> Rendered: FrameContext aus genau einem Window.Size, Render
 -> Resize: WindowResizedEvent über EngineContext.Events
 -> Close: Lifecycle.DisposeAll
```

Die tatsächliche Update-Reihenfolge in `EngineLoop.OnUpdate` ist `PreTick -> Tick -> FixedTick -> PostTick`. Die bestehende Ausführungsdokumentation beschreibt an einer Stelle `Fixed -> Update`; diese Dokumentation ist damit nicht codegenau und muss vor einer Lifecycle-Neufassung korrigiert werden.

`GameLifecycleAdapter` ist nur eine Runtime-Brücke: `Initialize` ruft `IGame.Initialize`, `Tick` ruft `IGame.Update`, `FixedTick` ruft `IGame.FixedUpdate`. Der Adapter besitzt das Game und den `IGameContext`, aber keine Engine-Ressourcen.

### Öffentlicher Game-Kontext

`IGameContext` ist aktuell ein monolithischer, durch Root vollständig befüllter Vertrag. Er verlangt immer:

```text
Logger, Time, Input, Cursor, Window, Camera,
Assets, Mesh, Texture, Shader, Material, Renderer
```

Damit kann ein Game derzeit nicht ohne Window, Grafik oder einzelne Asset-/Render-Module komponiert werden. Die API macht optionale Fähigkeiten nicht erkennbar, sondern drückt eine Vollausstattung aus.

## Ressourcen- und Besitzanalyse

### Ressourcenbesitzer

| Objekt/System | Aktueller Besitzer | Tatsächliches Verhalten |
| --- | --- | --- |
| `EngineOrchestrator`, Kontexte, Registries | Bootstrap/Orchestrator | Composition-Zustand; Orchestrator zerstört Module in umgekehrter Reihenfolge |
| `WindowBackend`, native Window | `WindowModule` über Backend/Facade | Wird gewired; `WindowModule.Dispose` löscht aktuell nur Referenzen, die native Freigabe bleibt Backend-Verantwortung bzw. ist nicht im Modul sichtbar |
| Input-Backend und Geräte | `InputModule` | Aktiviert und disposed Backend/Manager |
| Cursor-Backend und Manager | `CursorModule` | Modul disposed Manager; Backend-Lifetime ist im Code gesondert zu prüfen |
| Graphics-Backend, Device, Presenter | `GraphicsManager` innerhalb `GraphicsModule` | `GraphicsManager.Dispose` disposed das Backend; GPU-Ressourcen hängen an diesem Pfad |
| Image-Service | `TextureModule` | Wird aktiviert und disposed |
| Shader-/Mesh-/Material-Domänenobjekte | jeweiliges Modul/Manager/Facade | Logische Ressourcen, teilweise ohne eigene Backend-Lifetime |
| Runtime-Systemlisten | `EngineLifecycle` | Registry besitzt Registrierungsreferenzen, nicht automatisch die Modul-Lifetime |
| `IGame` und `GameContext` | Bootstrap/Adapter bis Runtime | Game wird nicht vom Adapter disposed; ein Game-Dispose-Vertrag existiert nicht |

### Orchestrierung versus Runtime-Logik

Nur orchestrierend sind vor allem `EngineBootstrap`, `EngineOrchestrator`, `RuntimeRegistry` und `EngineLoopRegistry`. Runtime-Logik liegt in `EngineLoop`, `EngineLifecycle`, `GameLifecycleAdapter` sowie den registrierten Managern.

Die Module sind nicht reine deklarative Kompositionsobjekte: Sie erzeugen Manager, Facades, Resolver und teilweise native/Backend-Ressourcen selbst. Insbesondere `GraphicsModule`, `InputModule`, `TextureModule` und `WindowModule` besitzen aktive Ressourcen- und Aktivierungslogik.

## B. Erkannte Architekturprobleme

### Harte Vollregistrierung

Die Modul-Liste in `EngineBootstrap` ist statisch und vollständig. Dadurch werden auch unbenötigte Systeme gebaut, verdrahtet, validiert und aktiviert. Ein Game, das nur Time und World benötigt, kann nicht ohne Window, Graphics und Renderer gestartet werden.

### Implizite Dependencies und Reihenfolgeabhängigkeit

Dependencies werden nicht als Modulmetadaten beschrieben. Sie sind in `Wire`-Implementierungen versteckt, zum Beispiel:

```text
Input   -> Window
Cursor  -> Window, Input
Graphics -> Window, Shader
Mesh    -> Graphics
Texture -> Graphics, ImageBackendService
Shader  -> Assets
Assets  -> Shader, Texture
Renderer -> Graphics, Mesh, Texture
```

Zusätzlich entsteht ein problematischer Zyklus in der aktuellen Verdrahtung:

```text
Assets -> Shader -> Assets
```

Die Registrierung `Assets` vor `Shader` löst diesen Zyklus nicht semantisch; sie sorgt nur dafür, dass beide Build-Phasen bereits Objekte erzeugt haben. Das Wire-Modell ist deshalb nicht für eine naive topologische Auflösung geeignet.

### Falsche globale Semantik durch EngineContext und GameContext

`EngineContext` wird zwar pro Build neu erzeugt, bündelt aber Engine- und Game-Runtime-Zustand gemeinsam und enthält einen einzigen EventBus sowie eine einzige Zeitquelle. `GameContext` exponiert alle Module als Pflichtzugänge.

Die Architektur erzwingt aktuell effektiv:

```text
ein Build -> ein Game -> ein EngineLoop -> ein Window
```

Das ist kein Singleton im technischen Sinn, aber eine starke Single-Instance-Annahme im Objektgraphen.

### Window als Lebensgrundlage

`Loaded` löst Aktivierung und Game-Initialisierung aus. `OnClose` löst den gesamten Modul-Dispose aus. `EngineLoop.Run` ist an `IWindow.Run` gebunden. Dadurch kann eine Window-freie GameInstance nicht laufen, und ein zweites Window hat keinen eigenen Loop-/Lifecycle-Besitz.

### Vermischte Zuständigkeiten

`WindowModule` erhält neben Window-Konfiguration auch Graphics-Konfiguration. `GraphicsModule` greift direkt auf `WindowModule`, `IWindowContext` und native Handle-Daten zu. `RendererModule` verdrahtet Mesh- und Texture-Factories über konkrete Root-Modultypen. Die Grenzen sind im aktuellen Übergang funktional, aber noch nicht stabile GameInstance-/Window-Verträge.

### Lifecycle-Risiken

Aktivierung und Runtime-Registrierung werden erst nach `Loaded` ausgeführt, obwohl `Validate` bereits vorher alle Module als vorhanden voraussetzt. Fehler während eines späteren `Loaded`-Handlers besitzen keinen zentralen Rollback-Pfad.

Der Modul-Dispose und der Runtime-Dispose sind außerdem getrennt: `EngineOrchestrator.RunDisposePhase` disposed Module, `EngineLifecycle.DisposeAll` disposed registrierte Runtime-Systeme. Eine explizite Ownership-Regel, wer welche Liste abschließend besitzt, ist nicht maschinenlesbar.

### Statische oder singletonartige Zustände

Im aktuellen TKE-Code wurden keine globalen Modul-Singletons gefunden. Statische Felder sind überwiegend Logging-Konstanten und Hilfsmethoden. `TKingEngine.Start` und `ConfigEngineLogging` sind statische Einstieg-/Factory-APIs, aber kein persistenter Engine-Zustand.

Der Suchbestand enthält ältere bzw. anwendungsnahe Quellen unter `Create your Adventure` mit Singleton-artigem `TimeManager`; diese gehören nicht zum aktuellen `TKingEngine.*`-Buildpfad und dürfen nicht als TKE-Ownership-Vorbild übernommen werden.

## C. Neue Zielarchitektur

### Verbindliche Scopes

| Scope | Bedeutung | Kandidaten aus dem aktuellen Bestand |
| --- | --- | --- |
| Engine | Genau einmal pro Engine-Host; koordiniert, besitzt aber keine zufälligen Game-Systeme | globale Konfiguration, Logging-Provider, Composition/Dependency-Plan, GameInstance-Verwaltung, optional Scheduler/Jobs |
| GameInstance | Eigenständige Simulation und deren benötigte Fähigkeiten | Game, Time, World/Scene, Input-Kontext, Camera, Renderer und Graphics, sofern angefordert |
| Window | Konkrete native Fensterinstanz mit eigenem Handle, Ereignissen, Surface-Zuordnung und Affinität | Window-Backend, Window-State, Window-Kontext |
| Shared | Nur wenn Lebensdauer und Nutzung tatsächlich zwischen Instanzen teilbar sind | Logger, immutable Konfiguration, Asset-Quellen/CPU-Cache nach bewusstem Vertrag, Job-System; nicht automatisch GPU-/Input-/Game-State |

### Systemzuordnung

| System | Ziel-Scope | Begründung |
| --- | --- | --- |
| Window | Window | Eine Engine kann mehrere Fenster besitzen; Window ist kein Engine-Globalzustand |
| Input | GameInstance plus Window-Bindung | Zustände und Mapping gehören zur Instanz; native Polling/Device kann pro Window oder bewusst Shared sein |
| Cursor | Window, optional GameInstance-Bindung | Cursorposition und Capture sind konkrete Window-/Device-Zustände |
| Camera | GameInstance | Kamera ist Teil der Simulation/Ansicht und kann pro Instanz mehrfach existieren |
| Time | GameInstance | Simulationstakt und Fixed-Step dürfen zwischen Instanzen unabhängig sein; monotone Clock kann Shared-Infrastruktur sein |
| Graphics | GameInstance oder bewusst Shared Device/Service | GPU-Device kann technisch geteilt werden, Presentation Surface und Ressourcen-Lifetime aber nicht pauschal global |
| Shader | Shared CPU/Asset-Schicht, GPU-Artefakt abhängig von Graphics-Device | Kompilierte Quellen können teilbar sein; Device-Module, Pipelines und Bindings nicht ohne Vertrag |
| Assets | Shared Quelle/Cache oder GameInstance-Registry | Sharing hängt von Immutable- und Cache-Lifetime ab; Loader darf nicht automatisch GPU-Objekte global besitzen |
| Mesh | GameInstance/GPU-Kontext; CPU-Daten eventuell Shared | Mesh-Bindings und GPU-Ressourcen sind device-/instanzgebunden |
| Texture | GameInstance/GPU-Kontext; dekodierte Bilddaten eventuell Shared | Texture-Objekte und Sampler sind GPU-Lifetime-abhängig |
| Material | GameInstance | Material referenziert Shader/Texture und ist render-/instanzbezogen |
| Renderer | GameInstance | Renderqueue, Kamera-/World-Sicht und Presentation-Ziel sind nicht global |
| World/Scene | GameInstance | Vollständige Isolation der Simulationsdaten |

Die Zuordnung ist eine Ownership-Entscheidung, keine Aussage darüber, wie viele Implementierungsobjekte später existieren. Shared ist nur zulässig, wenn der Vertrag Threading, Mutabilität, Cache-Invalidierung und Dispose eindeutig beschreibt.

### Ownership-Regeln

1. Die Engine besitzt globale Infrastruktur und GameInstance-Handles.
2. Eine GameInstance besitzt ihre instanzbezogenen Module, Registries, Runtime-Listen und Ressourcen.
3. Ein Window besitzt native Window-/Surface-Ressourcen und darf nicht die Engine- oder GameInstance-Lifetime steuern.
4. Ein Modul darf andere Module verwenden, aber nicht deren Lifetime oder Dispose auslösen.
5. Der Scope-Besitzer löst Dispose aus; abhängige Module geben nur ihre eigenen Bindings/Referenzen frei.
6. Eine Runtime-Registry registriert Ausführung, ist aber nicht automatisch Besitzer aller registrierten Objekte.

## D. Modulabhängigkeiten und Composition

### Festgestellte fachliche Kanten

Die aktuelle Implementierung beschreibt Dependencies durch konkrete `context.Get<T>`-Aufrufe. Die fachlich notwendige Kantenkarte lautet derzeit:

```text
Input       -> Window
Cursor      -> Window, Input
Camera      -> keine aktuelle Modulabhängigkeit
Time        -> keine aktuelle Modulabhängigkeit
Graphics    -> Window, Shader, GraphicsBackendService
Shader      -> Assets, ShaderCompiler
Assets      -> Shader, Texture
Mesh        -> Graphics
Texture     -> Graphics, ImageBackendService
Material    -> aktuell keine Wire-Kante, fachlich Shader, Texture
Renderer    -> Graphics, Mesh, Texture; fachlich zusätzlich Shader/Material
```

`Assets <-> Shader` ist ein Zyklus der aktuellen Implementierung. Für die Zielarchitektur muss zunächst die gemeinsame Asset-Quelle bzw. eine reine Loader-Abstraktion aus dem Zyklus herausgelöst werden. Das ist eine spätere Implementierungsaufgabe, keine Phase-1-Codeänderung.

### Ziel für deklarative Metadaten

Ein zukünftiger Modulvertrag soll mindestens ausdrücken können:

```text
ModuleId
Scope
RequiredModules / RequiredCapabilities
ProvidedCapabilities
LifecycleParticipation
ThreadAffinity
```

Die Beschreibung soll über explizite, typisierte Verträge erfolgen, nicht über blindes Reflection-Scannen von Konstruktoren oder privaten `Get`-Aufrufen. Die Composition Root soll daraus einen Dependency-Graphen bilden, fehlende Anforderungen melden, Zyklen erkennen und nur den transitiv benötigten Graphen instanziieren.

Beispielziel:

```text
Game requirements: Time, World
 -> Composition resolves Time, World
 -> no Window, Graphics, Renderer, Material, Texture or Mesh
```

Die Dependency-Resolution muss Scope-Grenzen berücksichtigen: Eine GameInstance darf eine Shared-Fähigkeit konsumieren, aber kein Window einer anderen Instance implizit übernehmen.

## E. Thread-Affinitäten

Die Einstufungen sind aus den verwendeten APIs und dem aktuellen Kontrollfluss abgeleitet. Sie sind Architekturvorgaben für spätere Ausführung, noch keine Parallelisierung.

| System | Einstufung | Begründung |
| --- | --- | --- |
| Native Window APIs | Main-Thread-Only / backend-spezifisch affine | `IWindow.Run`, Events, Center, Handle und UI-Message-Pump hängen am Plattformthread |
| Input | Window-/Main-Thread-affine im aktuellen Pfad | Backend wird aus Window-Kontext erzeugt und in Runtime vor/nach Update gepollt |
| Cursor | Main-Thread-Only / Window-affine | Native Cursor-/Capture-Operationen hängen am Window-Kontext |
| Graphics API | Render-Thread-Only oder explizit device-affine | Device, Presenter, Command Encoder und Present dürfen nicht unkoordiniert von mehreren Threads genutzt werden |
| Renderer | Render-Thread-Only für Command-Erzeugung/Submission; Datenaufbau ggf. Game-Thread | `RendererManager.Render` erzeugt Encoder und submitted direkt |
| Game Runtime | Game-Thread-affine | `IGame.Update`/`FixedUpdate` und die aktuelle Lifecycle-Liste sind sequenziell und nicht thread-safe |
| Ressourcenverwaltung | CPU-Loader potenziell Thread-Safe; GPU-Ressourcen device-/Render-Thread-affine | CPU-Daten und GPU-Objekte haben unterschiedliche Ownership-/Thread-Verträge |
| Lifecycle/Composition | Main-/Engine-Thread-only | Registrierung, Wire, Activate und Dispose verändern zentrale Listen und Objektgraphen |
| Logging | Thread-Safe als Zielvertrag | Logging wird aus allen zukünftigen Threads benötigt; konkrete Logger-Implementierung muss dies garantieren oder serialisieren |
| Scheduler/Job-System | Shared und Thread-Safe als Zielvertrag | Worker-Verwaltung ist Engine-Infrastruktur, Jobs bleiben aber Game-/Resource-Scope zugeordnet |

Keine aktuelle Registry (`ModuleContext`, `ServiceContext`, `EngineLifecycle`) darf ohne weiteren Vertrag als thread-safe angenommen werden.

## F. Offene Architekturentscheidungen

Vor Phase 2 oder spätestens vor der GameInstance-Komposition müssen folgende Punkte entschieden werden:

1. Ist ein EngineLoop ein Engine-Objekt, eine GameInstance-Ausführung oder ein eigener Loop pro Window?
2. Darf ein Window mehrere GameInstances bedienen, und wie wird Input dann zugeordnet?
3. Kann eine GameInstance mehrere Windows besitzen, welches Window ist das Primary-Window und wie werden Render-Targets gewählt?
4. Wie sieht die Window-losen Runtime aus: eigener Tick-Aufruf, Headless-Loop oder externer Scheduler?
5. Welche Graphics-Ressourcen werden pro Device, pro GameInstance und pro Window geteilt?
6. Wird Input pro Window, pro GameInstance oder als Shared-Device mit mehreren Consumer-Kontexten modelliert?
7. Wie wird die `Assets <-> Shader`-Zirkularität durch Asset-Quelle, Loader und GPU-Upload getrennt?
8. Wird `IGameContext` durch capability-/servicebasierte Teilkontexte ersetzt oder bleibt es ein zusammengesetzter Kompatibilitätsvertrag?
9. Welche Komponente besitzt Runtime-Registrierungen und wie wird Dispose bei abgebrochenem Activate mit Rollback garantiert?
10. Wie werden Thread-Affinitäten als Metadaten/Verträge sichtbar gemacht und geprüft?
11. Welche Module sind wirklich Shared und welche nur aufgrund des aktuellen Single-Instance-Bootstraps einmalig?

## G. Änderungen

In Phase 1 wurde ausschließlich diese Datei hinzugefügt:

```text
TKingEngine.Documentation/Architecture/Phase 1 - Architekturgrundlage.md
```

Begründung: Die Analyse ergab keinen kleinen, isolierten Codefix, der nicht bereits Window-System-, GameInstance- oder Dependency-Resolution-Design vorwegnehmen würde. Der aktuelle `EngineBootstrap` wurde daher nicht umgebaut, keine neuen globalen Singletons wurden eingeführt und keine API wurde künstlich erweitert.

Nicht als TKE-Änderungen behandelt wurden die bereits vorhandenen, vom Nutzer stammenden Worktree-Änderungen in:

```text
TKingEngine.Documentation/.obsidian/workspace.json
TKingEngine.Documentation/API/Obsidian/Personal/Todo/...
```

## H. Übergabe an Phase 2: Window System Overhaul

Für Phase 2 sind folgende Leitplanken jetzt festgelegt:

1. `Window` wird als konkrete Instanz modelliert, nicht als globale Engine-Ressource.
2. Native Window-Lifetime darf nicht mehr indirekt die gesamte Engine-Lifetime bestimmen.
3. `Window Loaded` ist kein allgemeiner Aktivierungsmechanismus für Engine oder GameInstance; es ist höchstens ein Window-/Surface-Bereitschaftssignal.
4. Window-Ereignisse müssen eine konkrete Window-Identität bzw. einen Window-Kontext tragen, sobald mehrere Fenster möglich sind.
5. `EngineLoop` darf nicht dauerhaft ein einzelnes `IWindow` als Pflichtkonstruktorabhängigkeit voraussetzen.
6. Window, Input und Cursor müssen getrennte Ownership-Verträge bekommen, auch wenn sie zunächst denselben nativen Backend-Kontext verwenden.
7. Graphics erhält weiterhin neutrale Surface-/Frame-Daten und keine öffentliche Plattform-/Vulkan-Abhängigkeit.
8. Close eines Windows darf nicht automatisch Dispose einer gesamten Engine oder aller GameInstances auslösen; die spätere Composition muss die Reaktion entscheiden.
9. Ein headless-fähiger GameInstance-Pfad bleibt zulässig und darf durch das Window-Design nicht ausgeschlossen werden.
10. Die bestehenden Registrierungs- und Dispose-Reihenfolgen bleiben bis zu einem bewusst geplanten Lifecycle-Umbau unverändert.

## Verbindliche Regeln für die nächsten Phasen

### Ownership

Scope-Besitzer erstellen, aktivieren und zerstören ihre Ressourcen. Nutzung ist nicht Besitz. Module dürfen fremde Dienste verwenden, aber nicht fremde Lifetime verwalten.

### Scope

Engine ist globaler Orchestrator, GameInstance ist Simulations- und Fähigkeitscontainer, Window ist konkrete Plattforminstanz, Shared ist eine begründungspflichtige Ausnahme.

### Lifecycle

Composition entscheidet zuerst über den Objektgraphen. Danach folgen Build, Config, Service Registration, Wire, Validate, Activate, Runtime Registration, Runtime und Dispose für genau den betroffenen Scope. Window-Events dürfen diese Reihenfolge nicht implizit ersetzen.

### Dependencies

Dependencies werden künftig über explizite, typisierte Modulmetadaten und Capabilities beschrieben. Konkrete Kontextzugriffe bleiben Implementierungsdetails und sind keine ausreichende Graphbeschreibung.

### Composition

Game-Anforderungen bestimmen den benötigten Graphen. Nicht angeforderte Module werden weder erzeugt noch gestartet. Fehlende Fähigkeiten und Zyklen müssen vor Activate diagnostiziert werden.

### Threading

Native Window und Cursor bleiben Main-Thread-affin. Graphics/Renderer werden Render-Thread-affin behandelt. Game-Lifecycle ist Game-Thread-affin. CPU-Loader, Logging und Jobs erhalten explizite Thread-Safety-Verträge.

### Isolation

Zwischen GameInstances müssen mindestens Time, Input-Mappings/-State, World, Camera, Runtime-Registrierungen, Renderer-Queues und instanzgebundene GPU-Ressourcen getrennt sein. Eine Instance darf keine mutable Registry oder Eventquelle einer anderen implizit verwenden.

### Sharing

Teilbar sind nur bewusst immutable oder synchronisierte Dienste, zum Beispiel Logging, Konfiguration, Job-Infrastruktur und ausgewählte CPU-Asset-Daten. Native Windows, Input-State, World-State, Runtime-Listen, Presentation-Surfaces und mutable GPU-Ressourcen sind nicht automatisch Shared.
