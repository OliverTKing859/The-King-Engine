# Configuration Phase 12 - Legacy Migration Inventory

## Status

Phase 12 ist auf dem aktuellen Arbeitsstand noch nicht vollständig abgeschlossen.
Die erste sichere Legacy-Bereinigung wurde durchgeführt; die noch aktiven alten
Pfade sind dokumentiert und bleiben erhalten, bis ein funktionales Äquivalent
für ihre Call Sites existiert.

Eine vollständige Löschung wäre aktuell falsch, weil der bestehende Startup- und
File-Reload-Pfad weiterhin von ihnen abhängt.

## Entfernt

Nach Referenzprüfung entfernt:

- `ISettingsRecreateHandler`
- `SettingsRecreateRequest`
- `SettingsRecreateRouter`
- `StartupWindowCoordinator`
- `SettingsFileDiscovery`
- `ConfigLoader.LoadMany(...)`
- `SettingsFileState.Valid`
- `SettingsFile.MarkValid()`
- `RuntimeSettingsChangeStatus.RequiresRecreate`
- `SettingsApplyStatus.RequiresRecreate`
- `SettingsReloadPolicy.RequiresRecreate`
- `SettingsFailureStage.Recreate`

## Erster migrierter Call-Path

Game-owned Startup-Configuration läuft jetzt über die neue öffentliche Grenze:

```text
Effective Configuration
  ↓
ConfigModule
  ↓
IConfig.TryGet<IGameConfiguration>
  ↓
CyAGame.Initialize
  ↓
CyAConfig
```

Dafür wurde `IGameConfigurationConsumer` entfernt. `CyAGame` liest seine
Startup-Configuration nun aus `game.Configuration`; `GameRuntimeBuilder` muss
den alten Consumer-Callback nicht mehr ausführen.

Der separate Game-Settings-Pfad (`IGameSettingsConsumer` / Provider) bleibt
vorläufig bestehen, weil er weiterhin für `CyASettings` und explizite Persistence
verwendet wird.

Begründung:

- Es existiert keine `ISettingsRecreateHandler`-Implementierung.
- Der direkte Runtime-Pfad verwendet keinen Recreate-Router.
- Der Policy Resolver erzeugte keinen `RequiresRecreate`-Status.
- `StartupWindowCoordinator` besitzt im Repository keinen Consumer.
- Discovery und `LoadMany` wurden vom aktiven Pfad nicht verwendet.
- Der `Valid`-File-State wurde nie erreicht.

## KEEP: Aktive technische Verantwortungen

| Typ | Status | Tatsächliche Verwendung |
|---|---|---|
| `ConfigurationDocument` | KEEP | Parser-, Merge- und ConfigModule-Boundary |
| `ConfigurationValue` | KEEP | neutrales Textmodell |
| `IConfigurationParser` | KEEP | Parser-Grenze |
| `IConfigurationWriter` | KEEP | Writer-Grenze |
| `ConfigLoader` | KEEP vorläufig | Source öffnen und Parser aufrufen |
| `ConfigurationSourceRegistry` | KEEP vorläufig | Engine/Game Source-Registrierung, Startup-Load, Legacy Save |
| `ConfigurationData` | KEEP vorläufig | bestehender Game-/Input-/Cursor-Übergabevertrag |
| `ConfigurationDataAdapter` | KEEP vorläufig | Legacy-Document-/Game-Contract-Konvertierung |
| `SettingsLoader` | KEEP vorläufig | Configuration-Consumer des File-Reloads |
| `SettingsParser` | KEEP vorläufig | Legacy-Settings-Reload-Parsing |
| `SettingsFile` | KEEP vorläufig | Reload-Consumer-Dateistatus |
| `SettingsRoot` | KEEP vorläufig | Settings-Quelle und Persistence-/Reload-Pfad |
| `ResourceWatcher` | MOVE abgeschlossen | generische Core-Hot-Reload-Infrastruktur |
| `ResourceChangeStabilizer` | MOVE abgeschlossen | generische Stabilisierung |
| `StableResourceChange` | MOVE abgeschlossen | generisches Consumer-Event |

## KEEP vorläufig: aktiver Legacy-Startup-Pfad

Der aktuelle Startup-Pfad verwendet weiterhin:

```text
ConfigurationSourceRegistry
  ↓
ConfigurationLoadResult
  ↓
EngineSettingsMapper
  ↓
EngineSettingsValidator
  ↓
RuntimeSettingsState
  ↓
RuntimeSettingsSnapshot
  ↓
WindowModule / GraphicsModule
```

Dieser Pfad ist noch aktiv, weil die Root-Wrapper und Backend-Verträge weiterhin
die alten `TKE.Internal`-Typen erwarten:

```text
Internal.Window.Config.WindowConfig
Internal.Graphics.Config.GraphicsConfig
Internal.Input.Backend.Config.InputConfig
```

Die neuen Module-Options aus Phase 5 sind noch nicht die tatsächlichen
Konstruktor- und Runtime-Verträge der Root-Module.

## KEEP vorläufig: aktiver File-Reload-Pfad

Der aktuelle Configuration-Consumer verwendet:

```text
TKE.Core.HotReload
  ↓
SettingsReloadCoordinator
  ↓
ExternalSettingsReloadPipeline
  ↓
SettingsLoader / SettingsParser
  ↓
EngineSettingsMapper
  ↓
EngineSettingsValidator
  ↓
RuntimeSettingsDiffCalculator
  ↓
RuntimeSettingsApplyRouter
```

Dieser Pfad ist noch nicht auf den neuen Configuration-State und modulbesitzende
Typed-Options migriert.

## KEEP vorläufig: Runtime/Persistence

Der direkte Game-Runtime-Pfad wurde in Phase 8 bereits vereinfacht:

```text
IRuntimeSettings.UpdateWindow(Mode)
  ↓
WindowModule
  ↓
WindowTransition
```

Für den externen Reload und explizite Persistence sind weiterhin aktiv:

- `RuntimeSettingsFacade`
- `RuntimeSettingsState`
- `RuntimeSettingsSnapshot`
- `SettingsWriter`
- `RuntimePersistenceState`
- `SettingsWriteOriginTracker`
- `RuntimeSettingsApplyRouter`
- `SettingsDiff`
- `SettingsChange`

Sie können erst entfernt werden, wenn der File-Reload-/Persistence-Consumer auf
die neue Options-/Configuration-Architektur umgestellt ist.

## Noch zu migrieren

### Module Options

Die neuen Options existieren, aber die aktiven Root-Module verwenden noch die
Legacy-Backend-Verträge. Erforderlich ist ein kontrollierter Übergang:

```text
ConfigurationDocument
  ↓
modulbesitzender Binding-Schritt
  ↓
WindowConfig / WindowSettings
GraphicsConfig / GraphicsSettings
InputConfig
  ↓
Module
```

Dabei darf kein neuer globaler `EngineSettingsMapper` entstehen.

### Validation

`EngineSettingsValidator` validiert weiterhin Window-Breite und -Höhe zentral.
Die Regeln müssen später zu den zuständigen Modul-Ownern verschoben werden.

### Game Contract

`IGameConfigurationConsumer`, `IGameSettingsConsumer` und
`IGameSettingsProvider` werden vom Game weiterhin aktiv verwendet. Eine Entfernung
erfordert eine bewusste Migration von `CyAConfig` und `CyASettings` auf `IConfig`.

### Persistence Sources

Der Legacy-Writer schreibt Engine-/Game-Settings nach festen Settings-Quellen.
Eine source-aware Aktualisierung des gemergten Documents ist noch nicht vorhanden.

## Migration Mapping

| Legacy | Neues System | Aktion |
|---|---|---|
| `EngineSettingsMapper` | modulbesitzende Options-Bindings | MIGRATE, noch aktiv |
| `MappedEngineSettings` | Window/Graphics Options | REMOVE nach Binding-Migration |
| `EngineSettingsValidator` | Modulvalidation | MIGRATE, noch aktiv |
| `ConfigurationDataAdapter` | öffentliche/Modul-Contracts | MIGRATE, noch aktiv |
| `ConfigurationLoadResult` | ConfigModule Source-State | REPLACE später |
| `RuntimeSettingsState` | Owner Runtime State | REPLACE später |
| `RuntimeSettingsSnapshot` | nur falls Reload-Diff erforderlich | EVALUATE |
| `SettingsDiff` | Consumer-/Owner-Change-Modell | EVALUATE |
| `RuntimeSettingsApplyRouter` | Owner-Module Apply | REPLACE später |
| `SettingsReloadCoordinator` | Core-HotReload Consumer | SIMPLIFY später |
| `ExternalSettingsReloadPipeline` | Configuration Consumer | REPLACE später |
| `SettingsWriter` | Document Persistence | SIMPLIFY später |
| `RuntimePersistenceState` | kleiner Dirty-State oder REMOVE | EVALUATE |
| `SettingsWriteOriginTracker` | Consumer-Loop-Schutz | EVALUATE |
| `SettingsRoot` / `SettingsFile` | generische Source/File-Modelle | REPLACE später |

## Warum Phase 12 hier noch nicht vollständig endet

Eine vollständige Entfernung des Legacy-Systems würde auf dem aktuellen Stand
mindestens gleichzeitig erfordern:

1. Root-Module auf neue Options-Typen umstellen.
2. Backend-Adapter zwischen `TKE.Internal` und `TKE.Modules` definieren oder
   entfernen.
3. Startup-Mapping und fachliche Validation pro Modul neu verdrahten.
4. File Reload auf den neuen Configuration-State umstellen.
5. Persistence source-aware machen.
6. Game-Configuration-Consumer migrieren.
7. Die bestehende Runtime-/Reload-Testabdeckung ersetzen.

Das ist eine zusammenhängende Migration, keine sichere reine Cleanup-Operation.
Die genannten Legacy-Typen wurden deshalb nicht nur umbenannt oder in eine neue
Wrapper-Hierarchie verschoben.
