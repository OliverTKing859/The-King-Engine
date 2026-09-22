# Configuration Phase 14 - Final Audit

## Build

```text
dotnet build The-King-Engine.sln --no-restore
```

Status: **PASS**

- 0 Fehler
- 0 Warnungen
- alle Solution-Projekte kompilieren

## Tests

```text
dotnet test The-King-Engine.sln --no-build --no-restore
```

Status: **PASS**

- 34 Tests erfolgreich
- 0 Fehler
- 0 übersprungen

## Configuration Loading

Status: **PARTIAL**

Der technische Ladeweg funktioniert:

```text
Engine.toml / Game.toml
  ↓
ConfigurationSourceRegistry
  ↓
ConfigLoader
  ↓
TomlConfigurationParser
  ↓
ConfigurationDocument
  ↓
ConfigurationDocumentMerger
  ↓
ConfigModule
```

Das effektive Document wird im neuen ConfigurationModule registriert und kann
über `IConfig` als `IGameConfiguration` gelesen werden.

Die Root-Module erhalten ihre Startup-Optionen jedoch weiterhin über den alten
Pfad:

```text
EngineSettingsMapper
  ↓
MappedEngineSettings
  ↓
RuntimeSettingsState
  ↓
Root Module Constructors
```

Die neuen `TKE.Modules.*.Options`-Typen sind daher noch nicht die alleinigen
aktiven Module-Configuration-Verträge.

## Configuration Writing

Status: **PARTIAL**

Der formatneutrale Writer-/File-Writer-Pfad funktioniert:

```text
ConfigurationDocument
  ↓
IConfigurationWriter
  ↓
ConfigurationDocumentFileWriter
  ↓
TOML File
```

Der Legacy-`SettingsWriter` erzeugt das Engine-Document jedoch weiterhin direkt
aus `RuntimeSettingsState` und entscheidet damit noch fachlich über Window-/
Graphics-Felder.

## Engine.toml

Status: **PARTIAL**

Engine-Source und Defaults werden geladen. Die effektive Configuration wird im
ConfigModule bereitgestellt.

Die konkrete typed Startup-Anwendung erfolgt aber weiterhin über den Legacy-
Mapper und die alten Internal-Config-Typen.

## Game.toml

Status: **PASS für Game-Config-Zugriff**

Game-owned Startup-Configuration ist über:

```text
IConfig.TryGet<IGameConfiguration>
```

erreichbar. `CyAGame` verwendet diesen Contract in `Initialize`.

Der separate Game-Settings-Consumer-/Provider-Pfad für `CyASettings` bleibt
vorläufig aktiv.

## Runtime Settings

Status: **PARTIAL**

Der tatsächlich verwendete Runtime-Use-Case funktioniert:

```text
CyAGame
  ↓
IRuntimeSettings.UpdateWindow(Mode)
  ↓
WindowModule
  ↓
WindowTransition
```

Andere Werte wie Width, Height, Resizable und VSync besitzen aktuell keinen
vollständig neuen modulbesitzenden Runtime-Apply-Pfad.

## Hot Reload

Status: **PASS für Core-Grenze, PARTIAL für Consumer-Migration**

Die generische Infrastruktur liegt unter:

```text
TKE.Core.HotReload
```

Sie kennt keine Configuration- oder Formattypen.

Configuration verwendet sie als Consumer. Der Consumer enthält jedoch weiterhin
die alte Load/Map/Validate/Diff/Apply-Pipeline.

## API

Status: **PASS**

Der Game-Zugriff erfolgt über:

```text
IGameContext.Configuration
  ↓
IConfig
```

Geprüft:

- keine TOML-Typen in `TKE.API`
- keine Parser-/Writer-Typen in `TKE.API`
- keine Hot-Reload-Typen in `TKE.API`
- Game referenziert nicht direkt `TKE.Infrastructure`
- Game referenziert nicht direkt `TKE.Core`

## Ownership

Status: **PARTIAL**

Neue Module-Options existieren:

```text
Window.Options
Input.Options
Graphics.Options
```

Die aktiven Root-/Backend-Konstruktoren verwenden jedoch weiterhin:

```text
TKE.Internal.Window.Config
TKE.Internal.Input.Backend.Config
TKE.Internal.Graphics.Config
```

Damit ist die neue Ownership strukturell vorbereitet, aber noch nicht vollständig
als alleinige Runtime-/Composition-Ownership umgesetzt.

## Legacy Scan

### Entfernt

- `IGameConfigurationConsumer`
- Recreation-Handler-/Request-/Router-Kette
- `StartupWindowCoordinator`
- `SettingsFile`-/`SettingsLoader`-/`SettingsParser`-Pfad
- `SettingsFileDiscovery`
- ungenutzte `LoadMany`-Overloads
- ungenutzte `Valid`-File-State-Übergänge
- nicht verwendete `RequiresRecreate`-Statuswerte

### Noch aktiv

| Legacy-Komponente | Aktiver Grund |
|---|---|
| `EngineSettingsMapper` | Root Startup und File Reload |
| `MappedEngineSettings` | Mapper-Ausgabe |
| `EngineSettingsValidator` | aktive Window-Validation |
| `RuntimeSettingsState` | Startup-/Reload-/Persistence-State |
| `RuntimeSettingsSnapshot` | File-Reload-Diff |
| `RuntimeSettingsDiffCalculator` | File-Reload |
| `SettingsReloadPolicyResolver` | File-Reload Apply-Policy |
| `RuntimeSettingsApplyRouter` | File-Reload Apply |
| `SettingsReloadCoordinator` | Core-HotReload-Consumer |
| `ExternalSettingsReloadPipeline` | File Reload Pipeline |
| `SettingsWriter` | explizite Legacy-Persistence |
| `RuntimePersistenceState` | Dirty/Failed-Persistence-State |
| `SettingsWriteOriginTracker` | Save→Reload-Loop-Schutz |
| `SettingsRoot` | aktiver Reload-/Persistence-Source-Pfad |

Diese Komponenten sind keine toten Dateien. Sie bilden aber weiterhin eine
Legacy-Architektur und verhindern den Abschluss der vollständigen Migration.

## Architecture Result

Status: **FAIL / NOT COMPLETE**

Die folgenden Abschlusskriterien sind noch nicht erfüllt:

- alte zentrale Mapper sind noch aktiv
- alte Runtime-State-/Snapshot-Strukturen sind noch aktiv
- alte Reload-Coordinator-/Pipeline-Strukturen sind noch aktiv
- alte Persistence-State-/Writer-/Origin-Strukturen sind noch aktiv
- Root-Module konsumieren weiterhin Legacy-Internal-Options
- neue Module-Options sind noch nicht die alleinigen aktiven Optionen

## Remaining Technical Debt

Die noch notwendige zusammenhängende Migration lautet:

```text
Legacy EngineSettingsMapper
  ↓
modulbesitzende Options-Bindings
  ↓
Window/Input/Graphics Root-Module-Verträge
  ↓
Legacy RuntimeSettingsState/Snapshot entfernen
  ↓
Reload-Consumer auf neue Owner-Apply-API umstellen
  ↓
SettingsWriter / Persistence-State / Origin-Tracker neu bewerten
```

Diese Arbeiten sollten nicht durch weitere Adapter oder Wrapper kaschiert werden.

## Final Architecture Assessment

```text
API boundary:              PASS
Neutral text model:        PASS
TOML isolation:            PASS
Core HotReload boundary:   PASS
Build/tests:               PASS
Startup document merge:    PASS
Typed module ownership:    PARTIAL
Runtime migration:         PARTIAL
Reload migration:          PARTIAL
Persistence migration:     PARTIAL
Legacy removal:            FAIL
```

Die Abnahmephase kann daher technisch nicht als vollständig bestanden gelten.
