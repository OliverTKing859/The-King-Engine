# Configuration Phase 9 - Hot Reload in TKE.Core

## Zielgrenze

Hot Reload liegt jetzt als generische technische Infrastruktur unter:

```text
TKingEngine.Core.HotReload
├── ResourceWatcher
├── ResourceChangeStabilizer
├── ResourceChange
├── ResourceChangeType
└── StableResourceChange
```

Die Core-Typen kennen keine:

- Configuration-Typen
- Settings-Typen
- TOML-/JSON-/YAML-Typen
- Shader
- Assets
- Localization
- Loader
- Parser
- Apply- oder Recreate-Logik

## Verantwortungsgrenze

Der Core beantwortet ausschließlich:

```text
Ressource geändert?
        ↓
Event erkennen
        ↓
Event stabilisieren
        ↓
StableResourceChange liefern
```

Nach `StableResourceChange` endet die Core-Verantwortung.

Ein Consumer entscheidet anschließend selbst:

```text
Configuration Consumer
  → Datei laden
  → parsen
  → validieren
  → vergleichen
  → anwenden
```

## Generische Typen

### `ResourceChangeType`

```text
Created
Changed
Deleted
Renamed
```

### `ResourceChange`

Enthält:

- Change Type
- relativen Ressourcenpfad
- optionalen vorherigen Pfad bei Rename

### `StableResourceChange`

Ist ein Change, der Debounce und Readability-Stabilisierung passiert hat.

### `ResourceWatcher`

Kapselt `FileSystemWatcher` und stellt bereit:

- Start
- Stop
- Dispose
- relative Resource-Pfade
- Filter als generischen Watcher-Parameter
- Created/Changed/Deleted/Renamed

Der Watcher kennt kein TOML. Ein Consumer kann beispielsweise `"*.toml"`
übergeben, aber diese Entscheidung liegt außerhalb des Core-Typs.

### `ResourceChangeStabilizer`

Verantwortung:

- Burst-Debounce
- Zusammenführen mehrerer Events je Ressourcenpfad
- Rename-Vorgänger berücksichtigen
- Warten, bis die Ressource lesbar ist
- Stable Change ausgeben

Er lädt, parsed oder validiert keine Ressourcen.

## Stabilization

Mehrere Events:

```text
Changed
Changed
Changed
```

werden zu einem stabilisierten Event zusammengeführt.

Bei einem Rename wird der vorherige Pfad erhalten. Bei Delete wird kein
Readability-Check durchgeführt.

Die bisherigen technischen Regeln wurden beibehalten:

- Debounce: 200 ms Standard
- Retry Delay: 50 ms Standard
- Max Attempts: 3

Diese Werte sind generische File-System-Stabilisierung und enthalten keine
Configuration-Semantik.

## Configuration als Consumer

Der bestehende Configuration-Consumer verwendet jetzt:

```text
TKE.Core.HotReload.ResourceWatcher
TKE.Core.HotReload.ResourceChangeStabilizer
TKE.Core.HotReload.StableResourceChange
```

`SettingsReloadCoordinator` bleibt dabei der Configuration-Consumer. Er entscheidet
weiterhin:

- ob `Game.toml` oder Engine-Settings betroffen sind
- wie geladen wird
- wie geparst wird
- wie gemappt wird
- wie validiert wird
- wie Runtime-Apply erfolgt

Diese Logik wurde nicht in `TKE.Core.HotReload` verschoben.

Der Configuration-Consumer verwendet aktuell den Filter `"*.toml"`, weil seine
eigene Reload-Domäne TOML-Dateien überwacht. Der Core kennt diese Entscheidung
nicht.

## Lifecycle und Ownership

Der Watcher wird weiterhin vom bestehenden Configuration-Reload-Consumer erzeugt
und in dessen Runtime-Aufbau gestartet. Damit bleibt die aktuelle Funktionalität
erhalten.

Langfristig ist die Zielrichtung:

```text
Core/Engine owns HotReload lifecycle
Consumer registers resource interest
Consumer handles StableResourceChange
```

Diese Phase führt keinen zusätzlichen Hot-Reload-Manager oder eine neue
Core-Lifecycle-Orchestrierung ein.

Start/Stop/Dispose sind im generischen Watcher vorhanden. Der bestehende
Configuration-Consumer beendet Watcher und Stabilizer weiterhin in seinem
`Dispose()`.

## Fehlerisolation

Hot Reload liefert nur Change-/Stabilization-Events. Consumer-Fehler bleiben im
Consumer:

```text
Configuration Parse Error
  → Configuration Consumer

Shader Compile Error
  → Shader Consumer
```

Ein Parser- oder Apply-Fehler wird nicht als Core-Hot-Reload-Fehler behandelt.

## Threading

`FileSystemWatcher` liefert Events asynchron. Der Stabilizer verwendet lokale
Synchronisierung und Cancellation Tokens, um überholte Events zu verwerfen.

Die bestehende Configuration-Schicht übernimmt das stabile Event anschließend in
ihre Runtime-Queue und verarbeitet es im TKE-PreTick. Hot Reload verändert damit
nicht direkt Engine- oder Game-State von einem FileSystemWatcher-Callback aus.

## Migrationstabelle

| Alter Bestandteil | Neue Position | Entscheidung | Begründung |
|---|---|---|---|
| `SettingsWatcher` | `TKE.Core.HotReload.ResourceWatcher` | MOVE / RENAME | FileSystemWatcher und Change Detection sind generisch |
| `SettingsChangeStabilizer` | `TKE.Core.HotReload.ResourceChangeStabilizer` | MOVE / RENAME | Debounce, Retry und Readability sind generisch |
| `SettingsFileChange` | `TKE.Core.HotReload.ResourceChange` | MOVE / RENAME | Pfad und Change Type sind ressourcenneutral |
| `SettingsFileChangeType` | `TKE.Core.HotReload.ResourceChangeType` | MOVE / RENAME | Created/Changed/Deleted/Renamed sind generisch |
| `StableSettingsChange` | `TKE.Core.HotReload.StableResourceChange` | MOVE / RENAME | stabilisierter Resource-Change |
| `SettingsFileChanger` | nicht vorhanden | UNKNOWN | im aktuellen Repository kein eigenständiger Typ |
| `ConfigLoader` | Infrastructure | KEEP | lädt/parst Documents, kein Watcher |
| `SettingsLoader` | Infrastructure | KEEP vorläufig | Consumer-spezifischer Reload-Loader |
| `SettingsParseException` | Infrastructure | KEEP vorläufig | Consumer-/Formatfehler, nicht Core |
| `SettingsReloadCoordinator` | Root/Configuration Consumer | DEFER | orchestriert Configuration-Semantik |
| `ExternalSettingsReloadPipeline` | Root/Configuration Consumer | DEFER | Load/Parse/Validate/Apply, nicht Hot Reload |

## Dependency Direction

Die gewünschte Richtung ist jetzt:

```text
TKE.Core.HotReload
  ↓
keine Configuration-/Format-/Resource-Fachtypen
```

Consumer hängen vom Core ab:

```text
TKE.Root Configuration Consumer
  ↓
TKE.Core.HotReload
```

`TKE.Core` referenziert weder `TKE.Infrastructure.Configuration` noch
`TKE.Modules.Configuration` oder TOML.

## Tests

Die Core-Tests prüfen:

- Change Detection für generische Ressourcen
- Start/Stop des Watchers
- Unterdrückung von Events nach Stop
- Coalescing mehrerer schneller Changes
- Ausgabe eines einzelnen Stable Changes

Die Tests verwenden keine Configuration-, TOML- oder Shader-Typen.

## Deferred

Nicht Bestandteil dieser Phase:

- zentraler `HotReloadManager`
- HotReloadRegistry
- Consumer-Discovery
- allgemeines Subscription-Framework
- Configuration-Hot-Reload-Neuaufbau
- Shader-Hot-Reload
- Asset-Hot-Reload
- Localization-Hot-Reload
- Änderungen an Settings-Diff, Apply oder Recreate
- neue Core-Thread-/Dispatch-Architektur

## Ergebnis

Die Trennung lautet jetzt:

```text
TKE.Core.HotReload
  erkennt und stabilisiert Ressourcenänderungen

Configuration Consumer
  interpretiert TOML und Configuration-Daten

Shader Consumer
  kompiliert und ersetzt Shader

Asset Consumer
  lädt und ersetzt Assets
```

Hot Reload ist damit kein Configuration-System mehr, sondern eine generische
Core-Infrastruktur.
