# Configuration Phase 11 - API / Game Integration

## Public Boundary

Die öffentliche Configuration-Grenze lautet:

```text
Game
  ↓
IGameContext.Configuration
  ↓
TKE.API.Module.Config.IConfig
  ↓
ConfigFacade
  ↓
ConfigManager / ConfigRegistry
```

Das Game erhält über `IGameContext` die öffentliche `IConfig`-Referenz. Der
konkrete `ConfigFacade` bleibt intern in `TKE.Modules.Configuration`.

## `IConfig`

Die öffentliche API bleibt bewusst klein:

```csharp
bool TryGet<TConfig>(out TConfig? configuration)
    where TConfig : class;
```

Der Vertrag kennt keine:

- `ConfigurationDocument`
- `ConfigurationValue`
- Parser
- Writer
- TOML-/JSON-/YAML-Typen
- File-System-Typen
- Hot-Reload-Typen
- Runtime-Snapshots
- Apply-/Recreate-Typen

Die Registry-Identität bleibt intern typbasiert. Öffentlich kann ein Game nur
Contracts lesen, die tatsächlich als öffentliche Contract-Typen vorgesehen sind.

## Öffentliches Game-Configuration-Contract

Das bereits vorhandene API-Contract:

```text
TKE.API.Core.Game.IGameConfiguration
```

wird für das effektive Startup-Configuration-Document verwendet.

Der Root-Composition-Pfad führt weiterhin:

```text
Engine.toml
+ Game.toml
  ↓
Effective ConfigurationDocument
  ↓
ConfigurationData
  ↓
IGameConfiguration registration in ConfigModule
```

Damit kann Game-Code, sofern erforderlich, über die öffentliche API lesen:

```csharp
if (game.Configuration.TryGet<IGameConfiguration>(out var configuration))
{
    configuration.TryGet("world", "chunk_distance", out int distance);
}
```

Die interne `ConfigurationDocument`-Struktur bleibt dabei verborgen.

## Runtime Settings

Runtime Settings bleiben ein separater öffentlicher Contract:

```text
IGameContext.Settings
  ↓
IRuntimeSettings
```

Der aktuelle tatsächlich unterstützte direkte Runtime-Use-Case ist:

```text
IRuntimeSettings.UpdateWindow(WindowSettingsChange)
```

Diese Trennung ist bewusst:

```text
IConfig
  → Startup-/Configuration-Contracts lesen

IRuntimeSettings
  → tatsächlich unterstützte Runtime-Änderungen auslösen
```

Eine zusätzliche Window-/Graphics-Sonder-API in `IConfig` wurde nicht erfunden.

## Persistence

Das Game erhält keinen Zugriff auf:

```text
IConfigurationWriter
ConfigurationDocument
TomlConfigurationWriter
```

Die bestehende explizite Persistence-Operation bleibt getrennt im vorhandenen
Runtime-Settings-Contract:

```text
IRuntimeSettings.Persist()
```

Eine Runtime-Änderung wird nicht automatisch gespeichert.

## ConfigFacade

`ConfigFacade` ist eine reine Boundary:

- implementiert `IConfig`
- delegiert `TryGet<TConfig>` an `ConfigManager`
- kennt keine TOML-Semantik
- kennt keine File-Watcher
- kennt keine Writer
- kennt keine Window-/Graphics-Backenddetails
- exponiert `ConfigManager`, `ConfigRegistry` und `ConfigState` nicht

Die Facade ist kein Loader, Persistence-Manager oder Runtime-Dispatcher.

## Game-Owned Configuration

Game-spezifische Configuration bleibt beim Game:

```text
Game
  ├── CyAConfig
  └── CyASettings
```

Das bestehende Game verwendet weiterhin:

```text
IGameConfigurationConsumer
IGameSettingsConsumer
IGameSettingsProvider
```

Diese Contracts bleiben Game-seitige fachliche Ownership. Das neue `IConfig`
Contract ersetzt sie nicht automatisch.

## Engine-vs-Game Ownership

Source-Ownership und Options-Ownership bleiben getrennt:

```text
Game.toml liefert einen Wert
  ≠
Game besitzt das Engine-Setting fachlich
```

Beispiel:

```text
GraphicsSettings.VSync
  → Graphics-owned
  → konkreter Wert kann aus Game.toml stammen
```

Das Game erhält keinen direkten Datei- oder Parserzugriff.

## Keine Leaks

Die folgenden Typen sind nicht Bestandteil der öffentlichen Game-API:

```text
ConfigurationDocument
ConfigurationValue
IConfigurationParser
IConfigurationWriter
TomlConfigurationParser
TomlConfigurationWriter
ResourceWatcher
StableResourceChange
SettingsDiff
RuntimeSettingsSnapshot
RuntimePersistenceState
SettingsRecreateRequest
```

`TKE.Core.HotReload` bleibt ebenfalls außerhalb der normalen Game-API.

## Assembly Boundary

Die Game-Anwendung referenziert weiterhin:

```text
TKE.API
TKE.Root
```

Sie benötigt keine direkte Referenz auf:

```text
TKE.Infrastructure
TKE.Core
TKE.Modules.Configuration
```

Die Root-Assembly stellt die intern zusammengesetzte Facade über den öffentlichen
GameContext bereit.

## Lifecycle

Die öffentliche Configuration ist erst nach dem Configuration-Lifecycle sinnvoll
verfügbar:

```text
Build
  ↓
ConfigModule.Config
  ↓
Configuration registration
  ↓
Wire
  ↓
Validate
  ↓
Activate
  ↓
Game.Initialize
```

Das Game wird erst nach `Activate` initialisiert und erhält damit eine bereits
aufgebaute `IConfig`-Referenz.

## Fehlergrenze

Das Game erhält keine internen Parser- oder File-System-Exceptions als öffentliche
Configuration-Typen.

Interne Fehler bleiben innerhalb der Engine-Lade-/Composition-Grenze. Für die
öffentliche API werden nur die bestehenden stabilen API-Contracts verwendet.

Eine neue globale öffentliche Exception-Hierarchie wurde nicht eingeführt.

## Tests

Die Tests prüfen:

- Zugriff auf die Facade über `IConfig`
- Retrieval eines öffentlichen `IGameConfiguration`-Contracts
- keine Notwendigkeit interner Registry-/Manager-Typen für den Contract
- bestehende Runtime-Settings-Nutzung über `IRuntimeSettings`
- Game- und Configuration-Assemblies bleiben von Infrastructure-Details getrennt

## Öffentliche API-Entscheidungen

| Fähigkeit | Öffentlicher Weg | Status |
|---|---|---|
| Startup Configuration lesen | `IConfig.TryGet<IGameConfiguration>` | verfügbar |
| Game-owned Config/Settings | `IGameConfiguration` / Game Consumer Contracts | verfügbar |
| Window Runtime Mode ändern | `IRuntimeSettings.UpdateWindow` | verfügbar |
| Runtime Settings speichern | `IRuntimeSettings.Persist` | explizit verfügbar |
| TOML lesen/schreiben | kein Game-API-Zugriff | intern |
| File Watcher abonnieren | kein Game-API-Zugriff | Core/Consumer intern |
| ConfigurationDocument verwenden | kein Game-API-Zugriff | intern |
| Parser-/Writer-Auswahl | kein Game-API-Zugriff | Infrastructure intern |

## Deferred

Nicht Bestandteil dieser Phase:

- öffentliche Typed-Contracts für alle Window-/Input-/Graphics-Options
- generische öffentliche Runtime-Settings-Set-API
- öffentliche Setting-Change-Notifications
- Game-API für Hot Reload
- öffentliche Source-/File-Auswahl
- öffentliche Format-Auswahl
- Entfernung der bestehenden Game-Configuration-Consumer-Contracts
- Migration von `CyASettings.Camera` in ein Engine-Camera-Contract

## Ergebnis

Die öffentliche Grenze bleibt klein und klar:

```text
Game
  ↓
TKE.API
  ├── IConfig
  ├── IGameConfiguration
  └── IRuntimeSettings
```

Die Game-Assembly kennt keine Infrastructure-Implementierung. Das neue
Configuration-System kann interne Documents und Registry-Einträge verwalten,
ohne diese Details nach außen zu leaken.
