# Configuration Phase 3 - Textformat-System

## TOML Library

Der konkrete Adapter verwendet `Tomlyn` in Version `2.10.1`. Die Bibliothek ist

Die Adapter liegen nun unter:

```text
TKE.Infrastructure.Text.Formats.TOML
├── TomlConfigurationParser
└── TomlConfigurationWriter
```

## Parser

`TomlConfigurationParser` implementiert:

```text
IConfigurationParser
```

Der Ablauf ist:

```text
Stream
  ↓
TomlSerializer.Deserialize<TomlTable>
  ↓
TomlTable / TomlArray rekursiv traversieren
  ↓
ConfigurationTable / ConfigurationArray / ConfigurationScalar
  ↓
ConfigurationDocument
```

Der Parser kennt keine Engine-, Game-, Window-, Input- oder Graphics-Bedeutung.
Tabellen werden ausschließlich als generische `ConfigurationTable`-Werte
repräsentiert.

Unterstützt werden:

- TOML-Strings
- Boolean-Werte
- Ganzzahlen
- Floating-Point-Werte
- TOML-Arrays
- verschachtelte TOML-Tabellen
- Inline Tables
- keine Tomlyn-spezifischen Datums-/Zeitobjekte; solche Werte werden derzeit als
  nicht unterstützte Formatwerte abgelehnt

## Writer

`TomlConfigurationWriter` implementiert:

```text
IConfigurationWriter
```

Der Ablauf ist:

```text
ConfigurationDocument
  ↓
ConfigurationTable / ConfigurationArray / ConfigurationScalar rekursiv traversieren
  ↓
TomlTable / TomlArray
  ↓
TomlSerializer.Serialize
  ↓
TOML-Stream
```

Der Writer enthält keine fachliche Kenntnis über einzelne Engine- oder Game-
Module. `WriteToFile` bleibt als bestehende technische Convenience-Funktion
erhalten; die neutrale Writer-Schnittstelle selbst schreibt nur in einen Stream.

## Datums- und Zeitwerte

Das neutrale Modell unterstützt bereits `DateTime`, `DateTimeOffset` und
`TimeSpan` als Scalar-Typen.

Tomlyn liefert TOML-Datums-/Zeitliterale als `Tomlyn.TomlDateTime`. Dieser
konkrete Bibliothekstyp wird nicht in das neutrale Modell übernommen.

Local-Date, Local-Time, Local-DateTime und Offset-DateTime werden daher in dieser
Phase als nicht unterstützte Adapterwerte abgelehnt. Es werden keine TOML-
spezifischen Sondertypen in `ConfigurationValue` eingeführt. Eine spätere Phase
kann eine begründete neutrale Date-/Time-Repräsentation ergänzen, falls die
Engine dafür eine konkrete Anforderung besitzt.

Diese Einschränkung verhindert, dass das neutrale Modell bereits in dieser Phase
eine umfangreiche Datums-/Zeitabstraktion erhält.

## Fehlerbehandlung

Der Parser unterscheidet syntaktische bzw. strukturelle TOML-Fehler von späteren
Configuration-Validierungs- und Application-Fehlern. Parsingfehler werden als
`FormatException` mit Source-Kontext weitergegeben.

Der Writer verwendet `FormatException` für nicht als TOML darstellbare neutrale
Werte, beispielsweise `null` oder `TimeSpan` im aktuellen TOML-Adapter. Datei-
und temporäre Schreibfehler bleiben technische `IOException`-Fehler der bereits
vorhandenen `WriteToFile`-Funktion.

## Round Trip

Die direkten Adaptertests unter
`TKingEngine.Test/Infrastructure/Text/Formats/TOML` prüfen:

- primitive TOML-Werte
- Tabellen und verschachtelte Tabellen
- Arrays
- Inline Tables
- Ablehnung aktuell nicht unterstützter TOML-Datums-/Zeitwerte
- TOML-Parsefehler
- Writer-Fehler bei nicht darstellbaren Null-Scalars
- semantischen Round Trip von `Document → TOML → Document`

Der Round Trip vergleicht rekursiv:

- Scalar-Werte
- Scalar-Typen
- Tabellen-Schlüssel
- Array-Reihenfolge
- verschachtelte Werte

Byteweise Gleichheit der TOML-Ausgabe wird nicht verlangt.

## Architecture

Die Abhängigkeit verläuft jetzt in die gewünschte Richtung:

```text
TKE.Infrastructure.Text.Formats.TOML
  ├── references Tomlyn
  └── implements IConfigurationParser/IConfigurationWriter
                 ↓
TKE.Infrastructure.Text.Configuration
  ├── ConfigurationDocument
  ├── ConfigurationValue
  ├── IConfigurationParser
  └── IConfigurationWriter
```

Der neutrale Namespace enthält keine TOML-Referenz. Es existiert weiterhin keine
automatische Format-Erkennung.

## Existing System

Die bestehende TOML-Infrastruktur wurde wiederverwendet. Die Parser- und Writer-
Implementierungen waren bereits rekursive Adapter und wurden nicht dupliziert.

Angepasst wurden ausschließlich:

- Namespace von `Infrastructure.Configuration.Formats.Toml` zu
  `Infrastructure.Text.Formats.TOML`
- bestehende Consumer-Referenzen
- direkte Tests der Parser-/Writer-Grenze

Die alten Loader, `SettingsParser`, Mapping-, Reload-, Persistence- und Runtime-
Systeme bleiben bestehen. Sie verwenden nun lediglich die neutralen Typen aus
Phase 2 und den weiterhin konkreten TOML-Adapter.

## Deferred Work

Nicht Bestandteil dieser Phase sind:

- Format-Erkennung
- JSON-/YAML-Adapter
- File Discovery
- allgemeine Source-Abstraktion
- Configuration Module
- Engine-/Game-Dateiintegration
- Config-/Settings-Mapping
- Runtime Settings und Apply
- Persistence-Orchestrierung
- Hot Reload und File Watching
- Entfernung der alten Loader-/Coordinator-/Router-Strukturen
