# Configuration Phase 1 - Fundament

## Current

Das bestehende Configuration-System ist weiterhin aktiv und bleibt in dieser Phase
unverändert. Die aktuellen Verantwortungen liegen verteilt in mehreren Assemblies:

```text
TKE.Root
  EngineBootstrap
  GameCompositionBuilder
  GameRuntimeBuilder
  Reload / Apply / Persistence

TKE.Composition
  Source Registry / Registration
  Mapping / Validation
  Runtime State / Diff
  Persistence

TKE.Infrastructure
  File Sources / Loading / Parsing
  ConfigurationDocument / ConfigurationValue
  TOML Parser / Writer
  Settings File Watching / Stabilization

TKE.Internal
  ConfigurationData

TKE.API
  IGameConfiguration
  IRuntimeSettings
  IConfig
```

Die aktuelle Runtime registriert feste Quellen für:

```text
Config/Engine.toml
Config/Game.toml
Config/Settings/Engine.toml
Config/Settings/Game.toml
```

`EngineSettingsMapper`, `EngineSettingsValidator`, `RuntimeSettingsState`,
`RuntimeSettingsDiffCalculator` und `RuntimeSettingsApplyRouter` kennen derzeit
konkret Window- und Graphics-Daten. Game-Configuration und Game-Settings werden
hingegen als `IGameConfiguration` weitergereicht und vom Game interpretiert.

Hot Reload liegt aktuell unter `TKE.Infrastructure.Configuration.HotReload`.
Der bestehende TOML-, Loader-, Writer-, Mapping-, Reload- und Persistence-Pfad
wurde in dieser Phase nicht migriert.

## Target

Die zukünftige Grenze ist fachlich wie folgt festgelegt:

```text
TKE.API
  IConfig

TKE.Modules
  Configuration
    ConfigModule
    ConfigManager
    ConfigRegistry
    ConfigState
    ConfigFacade

  Window
    Options
      WindowConfig
      WindowSettings

  Input
    Options
      InputConfig
      InputSettings

  Graphics
    Options
      GraphicsConfig
      GraphicsSettings

TKE.Infrastructure
  Text
    Configuration
      IConfigurationParser
      IConfigurationWriter
      ConfigurationDocument
      ConfigurationValue
    Formats
      TOML
      JSON
      YAML

TKE.Core
  HotReload
```

Diese Struktur ist zunächst eine Ownership- und Abhängigkeitsgrenze. Sie ist noch
keine Aufforderung, alle genannten Typen zu implementieren.

### Ownership

```text
Window owns WindowConfig and WindowSettings
Input owns InputConfig and InputSettings
Graphics owns GraphicsConfig and GraphicsSettings
Game owns its game-specific configuration and settings
Configuration manages registration, state, and distribution
Infrastructure reads and writes external text representations
Core owns general hot-reload mechanics
```

Das Configuration-Modul darf keine fachlichen Window-, Input- oder Graphics-
Optionen definieren. Es soll deren Verträge lediglich registrieren, verwalten und
verteilen.

### Config und Settings

`Config` beschreibt initiale bzw. strukturelle Werte. `Settings` beschreibt Werte,
die während der Runtime verändert, angewendet und gegebenenfalls gespeichert
werden können. Modul-Fallbacks, beispielsweise ein Window-Titel `"Game"`, bleiben
Eigentum des jeweiligen Moduls und gehören nicht in den zentralen Configuration-
Kern.

### Formatgrenze

`TKE.API`, `TKE.Modules` und der Configuration-Kern dürfen keine konkreten TOML-,
JSON- oder YAML-Typen kennen. Die formatneutrale Dokumentstruktur gehört unter
`TKE.Infrastructure.Text.Configuration`; konkrete Parser und Writer gehören unter
`TKE.Infrastructure.Text.Formats`.

Die aktuelle TOML-Implementierung bleibt vorerst an ihrem bestehenden Namespace,
damit keine funktionale Migration vorweggenommen wird.

### Hot-Reload-Grenze

Das langfristige Modell ist:

```text
TKE.Core.HotReload
  File/resource change detection and stabilization

Configuration
  Consumes hot-reload events and decides what configuration action follows
```

Die aktuelle settings-spezifische Watcher-Implementierung bleibt zunächst in
Infrastructure. Eine Verschiebung nach Core erfolgt erst in einer eigenen
Migrationsphase.

## Changes

In dieser Phase wurden bewusst nur folgende Fundamentänderungen vorgenommen:

1. `TKingEngine.API.Module.Config.IConfig` ist nun öffentlich sichtbar.
2. `IConfig` dokumentiert ausdrücklich, dass es keine Format-, Datei-, Parser-,
   Writer- oder Runtime-State-Details enthält.
3. Die Zielstruktur, Ownership-Regeln und Migrationsgrenzen sind in diesem
   Dokument festgehalten.

Es wurden keine bestehenden Loader, Parser, Writer, Mapper, Validatoren, Runtime-
States, Router, Coordinator oder Watcher umgebaut.

## Deferred

Folgende Arbeiten bleiben ausdrücklich späteren Phasen vorbehalten:

- Einführung eines echten `TKE.Modules.Configuration`-Moduls
- Entscheidung über die konkrete Member-Struktur von `IConfig`
- Migration der bestehenden `ConfigModule`-Stub-Datei aus `TKE.Root`
- Verschiebung der Window-, Input- und Graphics-Options in ihre Module
- Migration von `ConfigurationDocument` und `ConfigurationValue` in den Text-
  Namespace
- Migration der TOML-Implementierung in den Format-Namespace
- Einführung von JSON/YAML
- Vereinheitlichung von `ConfigLoader` und `SettingsLoader`
- Migration der Hot-Reload-Mechanik nach `TKE.Core.HotReload`
- modulbesitzendes Mapping und Validation
- modulbesitzendes Apply/Recreate
- Vereinheitlichung von Game- und Engine-Settings-Lifecycle
- Änderung der Dateipfade oder Umstellung auf `Options`

## Dependency Issues

Die folgenden Abweichungen bestehen weiterhin absichtlich:

### Composition kennt Infrastructure

`TKE.Composition` verwendet direkt Infrastructure-Typen wie
`ConfigurationDocument`, `ConfigurationSource`, `ConfigLoader` und
`TomlConfigurationWriter`. Das ist für den aktuellen Bestand funktional notwendig,
entspricht aber nicht der zukünftigen Grenze.

### Composition kennt konkrete Module

`EngineSettingsMapper`, `EngineSettingsValidator`, der Diff-Rechner und der
Policy-Resolver kennen Window-/Graphics-Pfade direkt. Diese Abhängigkeit wird erst
mit einer späteren modularen Options-/Handler-Migration entfernt.

### Root kennt Configuration-Fachlogik

`GameCompositionBuilder` erzeugt Input-Konfigurationen, verteilt rohe
`ConfigurationData` an Module und steuert den zentralen Engine-Settings-Pfad.
Das bleibt vorerst so, weil eine Änderung bereits eine funktionale Migration wäre.

### Root enthält einen leeren Configuration-Stub

`TKingEngine.Root/Engine/Modules/ConfigModule.cs` ist kein funktionsfähiges
Configuration-Modul und wird in dieser Phase nicht als neue Architektur aktiviert.
Ein bloßer paralleler Stub unter `TKE.Modules` würde keine echte Grenze schaffen
und wurde deshalb nicht angelegt.

### Hot Reload ist noch Infrastructure-spezifisch

`SettingsWatcher`, `SettingsChangeStabilizer` und die zugehörigen Change-Typen
kennen aktuell `SettingsRoot` und `*.toml`. Die allgemeine Core-Grenze ist daher
noch ein Zielbild und keine aktuelle Dependency.

`IGameConfiguration` und `IRuntimeSettings` bleiben bestehende öffentliche
Verträge. `IRuntimeSettings` ist aktuell Window-spezifisch und daher noch kein
vollständig allgemeiner Settings-Vertrag.

## Migration Notes

Die Einordnung ist vorläufig und beschreibt keine Änderungen dieser Phase.

| Bestand | Vorläufige Richtung | Begründung |
|---|---|---|
| `IConfig` | KEEP / weiterentwickeln | Öffentliche formatneutrale API-Grenze |
| `ConfigurationDocument` | MOVE | Ziel: `Infrastructure.Text.Configuration` |
| `ConfigurationValue` | MOVE | Ziel: `Infrastructure.Text.Configuration` |
| `IConfigurationParser` | MOVE | Ziel: formatneutrale Text-Grenze |
| `IConfigurationWriter` | MOVE | Ziel: formatneutrale Text-Grenze |
| `TomlConfigurationParser` | MOVE | Ziel: `Infrastructure.Text.Formats.TOML` |
| `TomlConfigurationWriter` | MOVE | Ziel: `Infrastructure.Text.Formats.TOML` |
| `ConfigLoader` | MERGE / REPLACE | mit einer formatneutralen Source-/Load-Grenze prüfen |
| `SettingsLoader` | MERGE / REMOVE | doppelter Datei-Ladepfad zum `ConfigLoader` |
| `SettingsParser` | MERGE / REMOVE | doppelter TOML-Parser-Orchestrator |
| `ConfigurationDataAdapter` | REPLACE | durch modulare Options-/Contract-Übergaben prüfen |
| `ConfigurationSourceRegistry` | MOVE / MERGE | spätere Registry-/Manager-Verantwortung |
| `EngineSettingsMapper` | REPLACE | Mapping soll zu den besitzenden Modulen wandern |
| `EngineSettingsValidator` | REPLACE | fachliche Regeln sollen bei Modulen liegen |
| `RuntimeSettingsState` | MOVE / REPLACE | späterer Configuration-State, ohne Modulwissen |
| `RuntimeSettingsSnapshot` | KEEP / MOVE | Previous/Current-Commit-Grenze bleibt potenziell nötig |
| `RuntimeSettingsDiffCalculator` | REPLACE | zentraler Window-/Graphics-String-Diff ist nicht skalierbar |
| `SettingsReloadCoordinator` | MOVE / REPLACE | Configuration soll Consumer sein, Core Hot Reload liefern |
| `SettingsWatcher` | MOVE | langfristig `TKE.Core.HotReload` |
| `SettingsChangeStabilizer` | MOVE | langfristig allgemeine Hot-Reload-Mechanik |
| `RuntimeSettingsFacade` | MOVE / REPLACE | späterer Configuration-Facade-/Runtime-Vertrag |
| `RuntimeSettingsApplyRouter` | REPLACE | modulbesitzende Apply-Grenzen erforderlich |
| `SettingsRecreateRouter` | UNKNOWN | nur bei konkreten Recreation-Handlern behalten |
| `SettingsWriter` | REPLACE | aktuell Engine-/Window-/Graphics-spezifisch |
| `SettingsWriteOriginTracker` | KEEP / MOVE | reale Watcher-/Persistence-Anforderung |
| `ConfigModule` unter `TKE.Root` | REMOVE / MOVE | leerer Stub, nicht aktivieren als Parallelarchitektur |

## Build und Tests

Diese Phase enthält keine funktionale Migration. Build und Tests sollten deshalb
gegen den gesamten aktuellen Arbeitsstand ausgeführt werden. Bereits vorhandene
Arbeitsbaumänderungen, insbesondere gelöschte Configuration-Tests und geänderte
Projektdateien, sind von dieser Phase unabhängig und werden nicht zurückgesetzt.
