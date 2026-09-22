# Configuration Phase 6 - Engine.toml / Game.toml

## Sources

Die Startup-Configuration verwendet zwei Quellen derselben technischen Pipeline:

```text
<project root>/Options/config/Engine.toml
<project root>/Options/config/Game.toml
```

Die bestehende Source-Registry registriert zusätzlich weiterhin die Settings-
Quellen unter:

```text
<project root>/Options/settings/Engine.toml
<project root>/Options/settings/Game.toml
```

Diese Settings-Quellen gehören weiterhin zum alten Runtime-/Persistence-System
und sind nicht Teil der neuen Startup-Merge-Pipeline.

## Data Flow

Der neue Startup-Fluss lautet:

```text
Engine.toml
  ↓
ConfigurationSourceRegistry
  ↓
ConfigLoader
  ↓
TomlConfigurationParser
  ↓
ConfigurationDocument
```

Der gleiche Pfad wird für `Game.toml` verwendet. Danach:

```text
Engine Document
      ↓
ConfigurationDocumentMerger
      ↑
Game Document
      ↓
Effective ConfigurationDocument
      ↓
TKE.Modules.Configuration.ConfigModule
      ↓
ConfigManager / ConfigRegistry
```

Das `ConfigModule` registriert das effektive neutrale Dokument als generischen
Configuration-Eintrag. Es kennt weder TOML noch Engine-/Game-Sektionsnamen.

Der Root-Composition-Pfad registriert das neue `ConfigModule` als erstes Modul.
Es wird damit durch den bestehenden Lifecycle geführt:

```text
Build
→ effective document registrieren
→ Config
→ Wire
→ Validate
→ Activate
→ Runtime
```

## Ownership

`Engine.toml` ist die Engine-Source und liefert Basiswerte. `Game.toml` ist die
Game-Source und liefert konkrete Game-Overrides. Die Source-Ownership ist nicht
die fachliche Options-Ownership:

```text
Game.toml liefert Window.Title
Window besitzt Window.Title fachlich
```

Das Configuration-System kennt diese fachliche Bedeutung nicht. Es führt nur die
neutralen Documents zusammen.

## Priority

Die Priorität ist explizit:

```text
Module Defaults
      ↓
Engine.toml
      ↓
Game.toml
```

In Phase 6 werden Defaults noch nicht aus dem neutralen Document erzeugt. Sie
bleiben in den jeweiligen Module-Options bzw. im bestehenden Runtime-System.
Ein fehlender externer Wert erzeugt keinen künstlichen Wert im Parser.

## Merge Rules

### Scalars

Ein im Game-Dokument vorhandener Scalar ersetzt den Engine-Scalar.

### Tables

Tables werden rekursiv gemerged. Eine partielle Game-Tabelle ersetzt nicht die
gesamte Engine-Tabelle:

```text
Engine: Window.Width, Window.Height, Window.Title
Game:   Window.Title

Result: Window.Width, Window.Height, Game.Window.Title
```

### Arrays

Arrays werden nicht elementweise gemerged. Ein vorhandenes Game-Array ersetzt
das Engine-Array vollständig.

Diese einfache Regel vermeidet eine unbegründete Array-Merge-Semantik.

### Missing Sources

```text
Engine.toml fehlt
→ Game.toml kann allein verwendet werden

Game.toml fehlt
→ Engine.toml bleibt effektive Basis

Beide fehlen
→ kein synthetisches Document; Module-/Legacy-Defaults bleiben zuständig
```

## Unknown Keys

Das neutrale Document bewahrt unbekannte Keys. Der Merge verwirft sie nicht und
kennt keine fachlichen Module.

Die aktuelle fachliche Behandlung bleibt wie im bestehenden System verteilt:

- unbekannte Engine-Keys werden von den vorhandenen Modul-/Mappingpfaden nicht
  verwendet
- es gibt in Phase 6 noch keine zentrale Warning- oder Error-Policy

Eine explizite Modding-/Unknown-Key-Policy ist für eine spätere Validation-/Apply-
Phase offen.

## Wrong Types

Der TOML-Parser bewahrt syntaktisch gültige Werte mit ihrem neutralen Typ.
Beispiel:

```toml
[Graphics]
VSync = "false"
```

wird als String geparst. Ob ein zuständiger Options-Binder einen Boolean erwartet,
ist keine Parserentscheidung.

Die vorhandenen Legacy-Mappingpfade behandeln bekannte typisierte Engine-Werte
weiterhin separat. Eine einheitliche fachliche Typvalidierung für die neuen
Module-Options ist nicht Teil dieser Phase.

## File Errors

Die technischen Fehlergrenzen bleiben getrennt:

```text
Datei fehlt / nicht lesbar
→ File-/Loader-Fehler

TOML syntaktisch ungültig
→ Parser-/FormatException

neutraler Wert fachlich ungeeignet
→ spätere Binding-/Validation-Phase

Runtime konnte Wert nicht anwenden
→ spätere Apply-/Runtime-Phase
```

Es wurde keine neue große Exception-Hierarchie eingeführt.

## Module Options Application

Das effektive Document wird jetzt durch das neue Configuration Module verwaltet.
Die bestehenden Window-/Input-/Graphics-Runtimepfade verwenden jedoch weiterhin
ihre Legacy-Typen aus `TKE.Internal` und die alten Composition-Mappings.

Der Grund ist die in Phase 5 dokumentierte Dependency-Grenze:

```text
Infrastructure / Graphics → Internal backend contracts
Modules                  → Graphics
```

Eine vollständige Typed-Options-Anwendung würde deshalb gleichzeitig:

- Backend-Adapter einführen
- `MappedEngineSettings` ändern
- Runtime-State-Typen ändern
- bestehende Apply-/Persistence-Pfade migrieren

Das wäre ein Phase-5-/Phase-6-übergreifender Refactor und wurde bewusst nicht
vorweggenommen. Die neue Pipeline ist daher bis zum generischen Document-Registry-
Punkt integriert; die modulbesitzende Typed-Bindung bleibt der nächsten
Migrationsphase vorbehalten.

## Tests

Die Phase-6-Tests prüfen:

- Engine-only-/Game-only-Merge-Grundlagen
- Game-Overrides
- partielle Tabellen-Overrides
- rekursive Tabellen
- vollständigen Array-Ersatz
- fehlende Quellen
- echten `Engine.toml`-/`Game.toml`-Load über `ConfigurationSourceRegistry`
- Registrierung des effektiven Documents durch die gemeinsame TOML-Pipeline

## Deferred

Bewusst nicht Bestandteil dieser Phase:

- fachliche Typed-Options-Bindung für Window/Input/Graphics
- zentrale Unknown-Key-Validation
- fachliche Typvalidierung aller Module-Options
- Engine-/Game-Persistence
- Writer-Verkabelung
- Runtime Settings
- Settings-Diff
- Hot Reload
- File Watching
- Apply/Recreate
- Entfernung der Legacy-Mapper und Legacy-Runtime-Typen
