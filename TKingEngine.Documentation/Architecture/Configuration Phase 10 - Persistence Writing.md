# Configuration Phase 10 - Persistence / Writing

## Writer Boundary

Der formatneutrale Schreibfluss lautet:

```text
ConfigurationDocument
        ↓
IConfigurationWriter
        ↓
ConfigurationDocumentFileWriter
        ↓
File
```

Die konkrete Formatimplementierung bleibt unter:

```text
TKE.Infrastructure.Text.Formats.TOML
└── TomlConfigurationWriter
```

`TomlConfigurationWriter` kennt TOML. `ConfigurationDocumentFileWriter` kennt
Datei-I/O und atomaren temporären Write. Keiner dieser Writer entscheidet, welche
fachlichen Werte gespeichert werden sollen.

## Atomic Write

Der technische Dateischreibvorgang ist jetzt vom TOML-Adapter getrennt:

```text
Document
  ↓
format writer writes temporary file
  ↓
temporary file closed
  ↓
replace destination
```

Bei Fehlern wird die temporäre Datei best-effort entfernt. Formatfehler bleiben
`FormatException`; Datei-/Replace-Fehler bleiben `IOException`.

## Apply und Save

Runtime Apply und Persistence sind getrennt:

```text
Runtime Change
  ↓
Owner Module Apply
  ↓
Runtime State
```

Optional:

```text
Save
  ↓
ConfigurationDocument
  ↓
IConfigurationWriter
  ↓
File
```

Die aktuelle `RuntimeSettingsFacade` schreibt nach einem Runtime-Apply nicht
automatisch. Sie markiert den Persistence-Zustand als Dirty. Persistenz erfolgt
erst über den expliziten `Persist()`-Aufruf.

Damit kann ein Apply erfolgreich sein, während ein späterer Save fehlschlägt,
ohne dass der Runtime-Zustand automatisch zurückgerollt wird.

## Aktuelle Source-Ownership

Der aktuelle Legacy-Persistence-Pfad verwendet:

```text
Engine runtime settings
  → Options/settings/Engine.toml

Game settings provider
  → Options/settings/Game.toml
```

Die fachliche Ownership und die Datei-Ownership bleiben getrennt:

```text
GraphicsSettings.VSync
  → fachlich Graphics-owned
  → konkreter persistierter Wert kann aus Game.toml stammen
```

Die Entscheidung, welcher Source ein Wert gehört, ist aktuell noch im alten
Composition-/Game-Persistence-Pfad festgelegt. Eine vollständige Source-aware
Persistence des gemergten Documents ist deferred.

## Effective Document vs Source Document

Das effektive Document:

```text
Engine.toml + Game.toml
```

ist keine eigenständige Datei.

Ein Save muss deshalb später explizit entscheiden:

```text
Runtime value
  ↓
Setting owner
  ↓
Persistence source
  ↓
source document update
  ↓
writer
```

Diese Source-aware Aufteilung ist im aktuellen Legacy-Writer noch nicht
vollständig umgesetzt.

## Analyse der bestehenden Persistence-Komponenten

### `SettingsWriter`

Aktuelle Verantwortung:

- erzeugt ein Engine-Document aus `RuntimeSettingsState`
- kennt Window-/Graphics-Felder
- serialisiert aktuell TOML
- schreibt `Options/settings/Engine.toml`

Bewertung:

```text
KEEP vorläufig / REPLACE später
```

Der Typ ist kein reiner Writer. Er enthält fachliche Entscheidung darüber, welche
Legacy-Engine-Felder gespeichert werden. Er bleibt deshalb als Legacy-Adapter
erhalten, bis Typed-Options und Source-Ownership vollständig migriert sind.

Der technische atomare File-Write ist aus dem TOML-Writer herausgelöst und liegt
jetzt in `ConfigurationDocumentFileWriter`.

### `RuntimePersistenceState`

Aktuelle Verantwortung:

```text
Clean
Dirty
Failed
```

Der State wird von `RuntimeSettingsFacade` verwendet, um einen expliziten Save
von einem noch nicht persistierten Runtime-State zu unterscheiden.

Bewertung:

```text
KEEP vorläufig / SIMPLIFY später prüfen
```

Er ist momentan noch nicht vollständig redundant, weil die öffentliche Runtime-
Facade einen Dirty-/Failed-Status intern verfolgt. Er ist kein Teil von Hot
Reload oder dem neutralen Document-Modell.

### `SettingsWriteOriginTracker`

Aktuelle Verantwortung:

- erwarteten eigenen Write registrieren
- Content-Hash und kurze Ablaufzeit speichern
- eigene Watcher-Rückmeldung erkennen

Bewertung:

```text
KEEP vorläufig / DEFER TO HOT-RELOAD-CONSUMER
```

Der Tracker löst ein reales Feedback-Problem im Legacy-Configuration-Reload:

```text
Save
  ↓
FileSystem Event
  ↓
Configuration Reload
```

Er wird nicht in den generischen Hot-Reload-Core verschoben. Eine spätere
Consumer-Architektur kann prüfen, ob Hashvergleich, Event-Coalescing oder eine
andere einfache Regel ausreicht.

## Unknown Fields

Der generische Writer kann ein vollständiges `ConfigurationDocument` schreiben.

Der aktuelle Legacy-`SettingsWriter` erzeugt jedoch ein neues, begrenztes Engine-
Document und bewahrt daher keine unbekannten oder fremden Felder. Das ist eine
bekannte Einschränkung des alten Persistence-Pfads:

```text
Legacy typed state
  → neues begrenztes Document
  → Writer
```

Die Erhaltung fremder Modding-Felder bei Source-Updates bleibt für die spätere
Source-aware Persistence offen.

## Fehlergrenzen

```text
Format nicht darstellbar
  → IConfigurationWriter / FormatException

Datei nicht schreibbar
  → ConfigurationDocumentFileWriter / IOException

Persistence-Entscheidung falsch
  → Configuration-/Persistence-Consumer

Runtime Apply fehlgeschlagen
  → Owner Module / Runtime API
```

Diese Fehler werden nicht in eine neue globale Exception-Hierarchie überführt.

## Hot Reload Trennung

Persistence und Hot Reload bleiben unabhängige Richtungen:

```text
State
  ↓
Persistence
  ↓
File
```

```text
File
  ↓
TKE.Core.HotReload
  ↓
Consumer
```

`ConfigurationDocumentFileWriter` kennt Hot Reload nicht. Der Hot-Reload-Core
kennt keinen Writer und keine Configuration.

## Keep / Simplify / Remove / Defer

| Bestandteil | Entscheidung | Begründung |
|---|---|---|
| `IConfigurationWriter` | KEEP | formatneutrale Serialization-Grenze |
| `TomlConfigurationWriter` | KEEP | TOML-Adapter |
| `ConfigurationDocumentFileWriter` | KEEP | generischer atomarer File-Write |
| `SettingsWriter` | KEEP vorläufig / REPLACE | Legacy-typed Engine-Document-Fabrik |
| `RuntimePersistenceState` | KEEP vorläufig / SIMPLIFY | Dirty/Failed für expliziten Save |
| `SettingsWriteOriginTracker` | KEEP vorläufig / DEFER | Legacy-Reload-Feedbackschutz |
| `RuntimeSettingsFacade.Persist` | KEEP | explizite öffentliche Save-Operation |
| `SettingsReloadCoordinator` | DEFER TO PHASE 9+ | Consumer-/Hot-Reload-Pfad |
| `SettingsWatcher` | MOVE bereits in Phase 9 | Core liefert nur stabile Events |

## Tests

Die neuen Infrastructure-Tests prüfen:

- Document-Schreiben über den neutralen File-Writer
- TOML-Serialization über den injizierten Format-Writer
- Erzeugung verschachtelter Zielverzeichnisse
- atomaren temporären Write
- Entfernung der temporären Datei nach erfolgreichem Abschluss

Die bestehenden Runtime- und TOML-Tests prüfen weiterhin Apply-/Round-Trip-
Verhalten.

## Deferred

Nicht Bestandteil dieser Phase:

- vollständige Source-aware Persistence für Engine/Game-Merge
- Preservation unbekannter/fremder Felder bei Teil-Updates
- automatische Save-Policy
- Save-on-Shutdown-Policy
- allgemeiner Dirty-State für alle Module
- Entfernung des Legacy-`SettingsWriter`
- Entfernung des Legacy-`SettingsWriteOriginTracker`
- JSON-/YAML-File-Writing
- Hot-Reload-Feedback-Neuarchitektur
- Persistence für neue Typed-Module-Options
