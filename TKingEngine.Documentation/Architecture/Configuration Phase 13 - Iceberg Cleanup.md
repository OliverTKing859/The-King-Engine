# Configuration Phase 13 - Iceberg Cleanup

## Ergebnis

Phase 13 hat nach Referenzprüfung eindeutig tote Legacy-Komponenten entfernt und
den aktiven File-Reload-Ladepfad auf die allgemeine Parser-Infrastruktur
vereinheitlicht.

Es wurde bewusst kein aktiver Runtime-/Reload-Pfad gelöscht, solange noch keine
neue modulbesitzende Replacement-Implementierung für dessen Call Sites existiert.

## Removed

Entfernt wurden:

- `IGameConfigurationConsumer`
- `ISettingsRecreateHandler`
- `SettingsRecreateRequest`
- `SettingsRecreateRouter`
- `StartupWindowCoordinator`
- `SettingsFileDiscovery`
- `SettingsFile`
- `SettingsFileState`
- `SettingsLoader`
- `SettingsParser`
- `SettingsLoadException`
- `SettingsParseException`
- `ConfigLoader.LoadMany(...)`
- `SettingsFileState.Valid`
- `SettingsFile.MarkValid()`
- `RuntimeSettingsChangeStatus.RequiresRecreate`
- `SettingsApplyStatus.RequiresRecreate`
- `SettingsReloadPolicy.RequiresRecreate`
- `SettingsFailureStage.Recreate`

## First completed migration

Der Game-Config-Call-Path verwendet nicht mehr den alten Root-Callback:

```text
Effective Configuration
  ↓
ConfigModule
  ↓
IConfig
  ↓
CyAGame.Initialize
```

`IGameConfigurationConsumer` wurde entfernt. Der Game-Settings-Pfad ist davon
bewusst getrennt und bleibt für `CyASettings` sowie explizite Persistence aktiv.

## File-Reload-Loader-Migration

Der Configuration-Reload-Consumer verwendet jetzt denselben allgemeinen Loader-
und Parser-Pfad wie Startup-Configuration:

```text
StableResourceChange
  ↓
ConfigurationSource
  ↓
ConfigLoader
  ↓
IConfigurationParser
  ↓
ConfigurationDocument
```

Der frühere parallele Weg:

```text
SettingsFile
  ↓
SettingsLoader
  ↓
SettingsParser
```

existiert nicht mehr.

## Kept Active

Folgende Komponenten besitzen weiterhin echte aktive Consumer:

| Bestandteil | Grund |
|---|---|
| `EngineSettingsMapper` | Startup- und File-Reload-Mapping der Legacy-Module |
| `MappedEngineSettings` | Rückgabe des aktiven Legacy-Mappers |
| `EngineSettingsValidator` | aktive Window-Validation vor Runtime-State-Erzeugung |
| `RuntimeSettingsState` | aktiver Startup-/Reload-/Persistence-State |
| `RuntimeSettingsSnapshot` | aktiver Reload-Diff-Vergleich |
| `RuntimeSettingsDiffCalculator` | aktiver externer Settings-Reload |
| `RuntimeSettingsApplyRouter` | aktiver externer Settings-Reload |
| `SettingsReloadCoordinator` | aktiver Configuration-Consumer des Core-HotReloads |
| `ExternalSettingsReloadPipeline` | aktiver Load/Map/Validate/Apply-Consumer |
| `SettingsWriter` | explizite Legacy-Engine-Persistence |
| `RuntimePersistenceState` | Dirty/Failed-Zustand der öffentlichen Persist-API |
| `SettingsWriteOriginTracker` | Schutz gegen eigene Save→Reload-Rückkopplung |
| `SettingsRoot` | aktive Settings-Source für Reload/Persistence |

Diese Typen sind weiterhin Legacy-Kandidaten, aber keine toten Klassen. Eine
Entfernung ohne vorherige Typed-Options-, Reload- und Persistence-Migration würde
aktiven Code brechen.

## Noch nicht abgeschlossen

Die folgenden Legacy-Blöcke bestehen noch:

```text
Legacy EngineSettingsMapper
Legacy RuntimeSettingsState/Snapshot
Legacy File-Reload Coordinator/Pipeline
Legacy Runtime Apply Router für File Reload
Legacy SettingsWriter
Legacy Persistence/Write-Origin-State
```

Der Grund ist die noch fehlende vollständige Verbindung zwischen:

```text
TKE.Modules.*.Options
```

und den tatsächlichen Root-/Backend-Konstruktoren.

## Keine Parallel-Neuschöpfung

Es wurden keine neuen Klassen als Ersatz für die entfernten Recreation-,
SettingsFile- oder Game-Configuration-Consumer-Strukturen eingeführt.

Die Migration verwendet vorhandene neue Grenzen:

- `IConfig`
- `ConfigModule`
- `ConfigManager`
- `ConfigurationDocument`
- `IConfigurationParser`
- `TKE.Core.HotReload`

## Verification

```text
dotnet build The-King-Engine.sln --no-restore
dotnet test The-King-Engine.sln --no-build --no-restore
```

Ergebnis:

- Build: erfolgreich, 0 Warnungen, 0 Fehler
- Tests: 34 erfolgreich
- `git diff --check`: keine relevanten Fehler

## Next Migration Boundary

Die nächste notwendige zusammenhängende Migration ist:

```text
Legacy EngineSettingsMapper
  ↓
modulbesitzende Options-Bindings
  ↓
Root-Module-Konstruktoren
  ↓
Legacy RuntimeSettingsState/Snapshot entfernen
```

Erst danach können die verbleibenden Reload- und Persistence-Klassen belastbar
entfernt werden.
