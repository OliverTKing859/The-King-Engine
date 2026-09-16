# Phase 4 - TOML

Status: TOML als technisches Standardformat integriert.

## Library

TKE verwendet `Tomlyn` Version `2.10.1` im Projekt
`TKingEngine.Infrastructure`.

Die Auswahl basiert auf:

- .NET-10-Kompatibilitaet
- TOML-1.1-Unterstuetzung
- Lesen und Schreiben ueber ein untypisiertes Tabellenmodell
- verschachtelte Tables und Arrays
- aktiver Pflege
- BSD-Clause-2-Lizenz
- keiner zusaetzlichen TOML-Abhaengigkeit fuer Root, API oder Game

Die Package-Referenz befindet sich ausschliesslich im Infrastructure-Projekt.

## Adaptergrenze

```text
ConfigLoader
    -> IConfigurationParser
        -> TomlConfigurationParser
    -> IConfigurationWriter
        -> TomlConfigurationWriter
```

`TomlTable`, `TomlArray` und `TomlSerializer` verlassen die Infrastructure
nicht. Parser und Writer arbeiten auf `ConfigurationDocument` sowie den
`ConfigurationValue`-Typen aus Phase 3.

## Lesen

`TomlConfigurationParser` liest einen Stream fuer eine einzelne
`ConfigurationSource`, wandelt Tables in `ConfigurationTable`, Arrays in
`ConfigurationArray` und primitive TOML-Werte in `ConfigurationScalar` um.

Es findet kein Binding auf `WindowConfig`, `GraphicsConfig`, GameConfig oder
andere fachliche Typen statt.

## Schreiben

`TomlConfigurationWriter` wandelt die formatneutrale Repräsentation in
Tomlyn-Modelle um und serialisiert sie als TOML. Der Writer unterstuetzt:

- Tables und verschachtelte Sections
- primitive Werte
- Arrays
- boolesche Werte
- Zahlen
- Strings
- TOML-kompatible Datums-/Zeitwerte

`WriteToFile` erzeugt bei Bedarf das Zielverzeichnis. Stream- und Dateifehler
werden nicht verschluckt.

`ConfigurationScalar(null)` und `TimeSpan` werden beim Schreiben abgelehnt,
weil TOML dafuer keinen entsprechenden skalaren Wert besitzt.

## Roundtrip

Die Kombination aus Parser und Writer erhaelt die semantische Struktur:

```text
TOML -> ConfigurationDocument -> TOML
```

Kommentare und originale Formatierung werden nicht als Bestandteil der
formatneutralen Repräsentation garantiert.

## Mehrere Dateien

`ConfigLoader.LoadMany` verarbeitet die vier Phase-2-Quellen unabhaengig. Der
Loader vermischt Engine Config, Game Config, Engine Settings und Game Settings
nicht. Die fachliche Owner-/Bereich-Zuordnung bleibt in der Root-Registrierung.

## Fehlerbehandlung

- fehlende Dateien: `FileNotFoundException` im Dateileser
- nicht lesbare Dateien: `IOException`
- ungueltiges TOML: `FormatException` mit Quellpfad und Originalexception
- ungueltige interne TOML-Werte: `FormatException`
- Schreibfehler: `IOException` mit Zielpfad

Die TOML-Library liefert Parserkontext einschliesslich Positionsinformationen
ueber die innere Exception; diese bleibt als InnerException erhalten.

## Offene Punkte fuer Phase 5

- Binding auf fachliche Engine-, Game- und Modul-Typen
- Defaults und Merge-Regeln
- Validierung fehlender Sections und Werte
- Bereitstellung geladener Dokumente im Lifecycle
- Runtime-Anwendung veränderbarer Settings
- JSON, JSON5 und YAML
- Hot Reload und Persistence
