# Configuration Phase 7 - Lifecycle

## Tatsächlicher Ablauf

Der Configuration-Kern ist als normales `IModule` in den vorhandenen TKE-
Lifecycle integriert. `ConfigModule` wird im `GameCompositionBuilder` vor den
anderen Runtime-Modulen registriert.

Der tatsächliche Ablauf ist:

```text
EngineBootstrap
  ↓
ConfigurationSourceRegistry lädt die vorhandenen Startup-Quellen
  ↓
GameCompositionBuilder erzeugt ConfigModule
  ↓
RegisterModules registriert ConfigModule zuerst
  ↓
RunBuildPhase
  ↓
Startup-Document wird dem ConfigModule zur Config-Phase vorgemerkt
  ↓
RunConfigPhase
  └── ConfigModule.Config registriert das effektive Document
  ↓
RunWirePhase
  ↓
RunValidatePhase
  ↓
RunActivatePhase
  ↓
RuntimePhase
```

Die übergeordnete Reihenfolge bleibt damit:

```text
Build
  ↓
Config
  ↓
Wire
  ↓
Validate
  ↓
Activate
  ↓
Runtime
```

## ConfigModule

`ConfigModule` implementiert den bestehenden `IModule`-Vertrag. Es besitzt keinen
eigenen Sub-Lifecycle.

Seine Lifecycle-Aufgaben sind:

### Build

Erzeugt:

- `ConfigState`
- `ConfigRegistry`
- `ConfigManager`
- `ConfigFacade`

### Config

Registriert das vorbereitete effektive Configuration-Document. Die Registrierung
erfolgt bewusst in `Config()`, nicht direkt während `Build()`.

Damit ist der Configuration-Sonderfall explizit:

```text
Build
  → interne Configuration-Komponenten erstellen

Config
  → Startup-Configuration in den Configuration-State übernehmen
```

### Wire

Der bestehende Module-/Service-Kontext wird akzeptiert. Das ConfigModule besitzt
keine Window-, Input- oder Graphics-Abhängigkeit und verbindet keine anderen
Module.

### Validate

Der Configuration-Lifecycle-State wird auf `Validated` weitergeführt. Es findet
keine neue fachliche Window-/Graphics-/Input-Validation statt.

### Activate

Das ConfigurationModule markiert sich als aktiv. Es aktiviert keine anderen
Module und startet keine Runtime-Ressourcen.

### Runtime

Das ConfigurationModule registriert keine Runtime-Systeme. Es bleibt als
Configuration-Facade/Manager verfügbar.

## Configuration Availability

Nach `Config()` ist das effektive Document im `ConfigManager` registriert.
Damit ist die Configuration vor `Wire()` und allen späteren Phasen verfügbar.

```text
ConfigModule.Config()
  ↓
ConfigManager.Register(effectiveDocument)
  ↓
Wire kann auf ConfigFacade / ConfigState zugreifen
```

Das Game erhält über `IGameContext.Configuration` die öffentliche `IConfig`-
Grenze. Es erhält nicht `ConfigManager`, `ConfigRegistry` oder `ConfigState`.

## Fehlerverhalten

Wenn die Registrierung während `Config()` fehlschlägt, wird der State nicht auf
`Configured` gesetzt. Der bestehende Orchestrator kann die nachfolgenden Phasen
nicht erfolgreich fortsetzen.

Wenn später `Validate()` fehlschlägt, ruft der bestehende Lifecycle kein
`Activate()` für die nachfolgende Ablaufsteuerung auf. Es wurde keine parallele
Fehlerorchestrierung eingeführt.

## Defaults und typed Options

Defaults bleiben Eigentum der Module-Options. Das ConfigurationModule kennt keine
Window-, Input- oder Graphics-Defaults.

Der aktuelle Startup-Document-Load ist in den bestehenden Root-/Composition-
Pfad eingebettet, weil die Legacy-Mapping- und Runtime-Pipeline ihre geladenen
Dokumente weiterhin vor der Modulregistrierung benötigt.

Die Übergabe des effektiven Documents in den neuen `Config()`-Schritt ist deshalb
die neue Lifecycle-Grenze. Die vollständige Typed-Options-Bindung ist noch nicht
Teil dieser Phase; sie würde die in Phase 5 dokumentierte Legacy-Adapter- und
Runtime-Migration erfordern.

## Kein neuer Coordinator

Es wurden keine neuen Lifecycle-Coordinator-, Router-, Resolver- oder Pipeline-
Klassen eingeführt.

Verwendet werden ausschließlich:

- `EngineBootstrap`
- `GameCompositionBuilder`
- `EngineOrchestrator`
- bestehender `IModule`-Lifecycle
- `ConfigModule`

Die vorhandenen Runtime-Settings-Typen bleiben außerhalb dieses Startup-
Lifecycles.

## Abgrenzung zum Runtime-Reload

Nicht Teil des Configuration-Lifecycle sind:

- `SettingsWatcher`
- `SettingsReloadCoordinator`
- `SettingsReloadPolicyResolver`
- `RuntimeSettingsDiffCalculator`
- `RuntimeSettingsSnapshot`
- `RuntimeSettingsApplyRouter`
- `SettingsRecreateRouter`
- `SettingsWriter`
- `SettingsWriteOriginTracker`

Diese Komponenten bleiben im bestehenden Runtime-/Reload-System.

## Tests

Die Configuration-Module-Tests prüfen:

- dass Startup-Configuration erst in `Config()` registriert wird
- dass sie vor `Wire()` verfügbar ist
- dass die Lifecycle-Reihenfolge eingehalten wird
- dass ein Fehler in `Config()` den State bei `Built` belässt
- dass ein fehlgeschlagener Config-Schritt nicht in `Wire()` fortgesetzt werden
  kann
- dass `IConfig` nur die kontrollierte Zugriffsschicht darstellt

## Offene Migrationsgrenze

Der aktuelle Code besitzt weiterhin zwei Ebenen:

```text
Neue Lifecycle-Grenze:
Engine/Game Documents → ConfigModule → ConfigState

Legacy-Binding:
Documents → ConfigurationData / EngineSettingsMapper
           → alte Internal Config-Typen / Runtime-State
```

Diese Trennung ist bewusst sichtbar und dokumentiert. Phase 7 migriert nicht
automatisch die Runtime-Settings-Architektur in den neuen Lifecycle.
