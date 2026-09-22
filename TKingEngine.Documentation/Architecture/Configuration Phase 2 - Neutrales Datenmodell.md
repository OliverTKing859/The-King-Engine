# Configuration Phase 2 - Neutrales Datenmodell

## Implementiert

Die bereits vorhandenen neutralen Configuration-Typen wurden in die in Phase 1
festgelegte Text-Grenze verschoben:

```text
TKE.Infrastructure.Text.Configuration
├── ConfigurationDocument
├── ConfigurationValue
├── IConfigurationParser
└── IConfigurationWriter
```

Es wurde kein neuer Parser, Writer, Loader, Watcher, Router oder Coordinator
implementiert. Die bestehenden TOML-Implementierungen verwenden weiterhin die
neuen neutralen Typen, behalten aber ihren bisherigen Format-Namespace.

## Datenmodell

`ConfigurationDocument` enthält:

```text
ConfigurationDocument
├── ConfigurationSource Source
└── ConfigurationTable Root
```

`ConfigurationSource` ist lediglich technische Source-Metadaten und kein TOML-,
JSON- oder YAML-Typ. Die eigentlichen Daten liegen im neutralen Root-Baum.

`ConfigurationValue` ist eine abstrakte neutrale Basisklasse mit drei konkreten
Wertformen:

```text
ConfigurationScalar
ConfigurationTable
ConfigurationArray
```

### Primitive Werte

`ConfigurationScalar` unterstützt:

- `null`
- `string`
- `bool`
- signierte und unsigned Ganzzahlen
- `float`, `double`, `decimal`
- `DateTime`
- `DateTimeOffset`
- `TimeSpan`

Die erlaubten Scalar-Typen werden beim Erzeugen geprüft. Unbekannte oder
beliebige mutable `object`-Werte werden nicht akzeptiert.

### Tabellen und Arrays

`ConfigurationTable` enthält eine schreibgeschützte Kopie einer
`string`-zu-`ConfigurationValue`-Zuordnung.

`ConfigurationArray` enthält eine schreibgeschützte Kopie einer geordneten Liste
von `ConfigurationValue`-Objekten.

Dadurch sind beliebige verschachtelte Kombinationen darstellbar, ohne dass das
Modell die Bedeutung von Sections wie `Window`, `Input` oder `Graphics` kennt.

## Mutability-Entscheidung

Das Modell verwendet Records und exponiert nur Read-only-Collections. Tabellen und
Arrays kopieren ihre Eingangssammlungen beim Erzeugen. Das verhindert, dass ein
Parser oder sein temporärer Eingabepuffer die bereits erzeugte Dokumentstruktur
nachträglich verändert.

Die enthaltenen Scalar-Werte sind auf bekannte primitive bzw. immutable-nahe
Framework-Typen beschränkt. Runtime-Settings-Snapshots, atomare Commits und
Thread-Synchronisierung sind ausdrücklich nicht Teil dieses Modells.

Diese Entscheidung ermöglicht späteres Round-Tripping über Parser und Writer,
ohne bereits eine Runtime-Mutability-Architektur vorwegzunehmen.

## Parser-/Writer-Grenze

Der Parser-Vertrag lautet:

```text
External Stream + neutral Source metadata
              ↓
IConfigurationParser
              ↓
ConfigurationDocument
```

Der Writer-Vertrag lautet:

```text
ConfigurationDocument
              ↓
IConfigurationWriter
              ↓
External Stream
```

Parser und Writer bleiben getrennte Interfaces. Ein gemeinsamer Serializer wurde
nicht eingeführt.

Die Interfaces kennen keine TOML-, JSON- oder YAML-Klassen. Format-spezifische
Implementierungen können sie später implementieren.

## Bestehende Typen

Die vorherigen Typen unter `TKE.Infrastructure.Configuration.Models`,
`...Parser` und `...Writer` waren bereits inhaltlich formatneutral:

- sie enthielten keine Tomlyn-Typen
- sie modellierten Scalar, Table und Array generisch
- sie trennten Parser und Writer
- sie kopierten Collections beim Erzeugen

Deshalb wurden sie nicht dupliziert, sondern in den neuen Namespace
`TKE.Infrastructure.Text.Configuration` verschoben. Die bestehenden Loader,
Composition-Klassen und TOML-Implementierungen wurden nur auf den neuen Namespace
aktualisiert.

`ConfigurationSource` blieb vorerst unter `Infrastructure.Configuration.Sources`,
weil die Source-/Datei-Migration nicht Bestandteil dieser Phase ist.

## Nicht enthalten

Bewusst nicht Teil des Datenmodells sind:

- TOML-, JSON- oder YAML-Semantik
- Format-Erkennung
- Dateisuche und Datei-I/O
- `Engine.toml` oder `Game.toml`
- Config-/Settings-Ownership
- Window-, Input- oder Graphics-Typen
- Mapping und Validation
- Runtime State, Snapshot oder Diff
- Persistence
- Reload und Hot Reload

## Tests

Die Tests unter `TKingEngine.Test/Infrastructure/Text/Configuration` prüfen:

- Null-, String-, Boolean-, Integer- und Floating-Point-Werte
- Erhalt der konkreten Scalar-Typen
- Ablehnung nicht unterstützter Scalar-Typen
- Arrays und verschachtelte Tabellen
- Kopieren der Eingabe-Collections
- Erzeugung eines neutralen `ConfigurationDocument`

Die Tests verwenden keine TOML-, JSON- oder YAML-Bibliothek.

## Offene Entscheidungen

- Ob `ConfigurationSource` später ebenfalls unter `Text.Configuration` oder eine
  allgemeinere Source-Abstraktion verschoben wird
- Ob `ConfigurationScalar` langfristig weitere neutrale Framework-Typen erlaubt
- Ob ein expliziter `ConfigurationValueKind` benötigt wird
- Ob Interfaces und neutrale Dokumenttypen langfristig öffentlich oder intern
  bleiben sollen
- Ob Round-Trip-Metadaten wie Kommentare oder Formatierung überhaupt erhalten
  werden müssen
