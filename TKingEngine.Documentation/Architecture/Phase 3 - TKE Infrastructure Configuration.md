# Phase 3 - TKE.Infrastructure.Configuration

Status: Technisches Fundament ohne konkreten Parser.

## Datenfluss

```text
ConfigurationSource
        -> IConfigurationSourceReader
        -> ConfigLoader
        -> IConfigurationParser
        -> ConfigurationDocument
        -> ConfigurationTable / ConfigurationValue
```

`TKE.Infrastructure.Configuration` kennt nur technische Quellen, Streams,
Parser-Vertraege und formatneutrale Daten. Es kennt keine CyA-Typen und keine
Bedeutung von Window, Graphics, Game oder Mod-Werten.

## Neue Infrastruktur

- `ConfigurationSource`: absolut aufgeloester Pfad einer externen Quelle
- `IConfigurationSourceReader`: Grenze fuer Quellen-/Dateizugriff
- `FileConfigurationSourceReader`: einfache Dateisystem-Implementierung
- `IConfigurationParser`: Formatgrenze fuer spaetere TOML-/JSON-/YAML-Parser
- `ConfigLoader`: laedt eine Quelle oder mehrere Quellen ueber einen Parser
- `ConfigurationDocument`: Parserergebnis mit Quellbezug und Root-Tabelle
- `ConfigurationValue`, `ConfigurationScalar`, `ConfigurationTable` und
  `ConfigurationArray`: verschachtelte, formatneutrale Datenreprasentation

Die Parser-Grenze ist absichtlich ein kleiner Vertrag. Es gibt keine Factory-
Hierarchie und keine konkrete Parserimplementierung in dieser Phase.

## Mehrere Quellen

`ConfigLoader.LoadMany` verarbeitet eine Liste unabhaengiger
`ConfigurationSource`-Objekte und liefert ein Dokument je Quelle. Die Owner-
und Bereichsinformation bleibt in der Phase-2-Registrierung im Root:

```text
Engine Config    -> ConfigurationFileRegistration(Engine, Config, Source)
Game Config      -> ConfigurationFileRegistration(Game, Config, Source)
Engine Settings  -> ConfigurationFileRegistration(Engine, Settings, Source)
Game Settings    -> ConfigurationFileRegistration(Game, Settings, Source)
```

Der Loader interpretiert diese Informationen nicht. Er verarbeitet nur die
uebergebenen Quellen in der vorgegebenen Reihenfolge.

## Dateizugriff

Der vorhandene `AssetsLoader` bleibt unveraendert. Er ist an den Asset-Root,
`base`/`modded`-Prioritaeten und Asset-Pfade gebunden und ist daher kein
geeigneter allgemeiner Configuration-Reader. Die neue
`FileConfigurationSourceReader` ist bewusst kleiner und nur fuer eine bereits
registrierte Quelle zustaendig.

Ein alternativer Reader kann spaeter fuer andere technische Quellen eingesetzt
werden, ohne den Loader oder Parser zu veraendern.

## Interne Repräsentation

Die Struktur ist absichtlich nicht an `WindowConfig`, `GraphicsConfig` oder
andere fachliche Typen gebunden:

- `ConfigurationTable` bildet Sections und verschachtelte Objekte ab.
- `ConfigurationArray` bildet geordnete Listen und Arrays ab.
- `ConfigurationScalar` erlaubt primitive Werte sowie gaengige Zeitwerte.
- `ConfigurationDocument` verbindet die Root-Tabelle mit ihrer Quelle.

Das Binding auf fachliche Besitzer bleibt ausserhalb dieser Infrastructure.

## Fehler und fehlende Quellen

Die Phase-2-Registrierung darf fehlende Dateien registrieren und ueber `Exists`
anzeigen. Der konkrete `FileConfigurationSourceReader` wirft beim expliziten
Lesen einer fehlenden Quelle eine `FileNotFoundException`. Damit wird ein
fehlender Zugriff nicht verschluckt, waehrend die spaetere Orchestrierung noch
entscheiden kann, ob Defaults verwendet werden.

## Lifecycle und Ownership

Die Configuration-Infrastruktur ist kein Modul und wird nicht in den
Orchestrator eingetragen. TKE/Root initiiert die Registrierung und wird spaeter
den Ladezeitpunkt in der bestehenden Lifecycle-Komposition festlegen.

Infrastructure liefert nur technische Dokumente. Engine, Game und spaeter Mods
bleiben Besitzer ihrer fachlichen Definition, Defaults, Validierung und des
Bindings auf konkrete Settings-/Config-Typen.

## Phase 4 offen

- TOML-Library und konkreter TOML-Parser
- TOML-Typmapping auf `ConfigurationValue`
- Parserauswahl pro Quelle
- Binding und Validierung pro Besitzer
- Default-Merge bei fehlenden oder unvollstaendigen Dateien
- Bereitstellung der Engine- und Game-Dokumente im jeweiligen Lifecycle

Nicht enthalten sind weiterhin Hot Reload, Persistence, Mod-Configuration und
Runtime-Anwendung von Settings.
