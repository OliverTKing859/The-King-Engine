# Phase 5 Nachtrag - Configuration-Strukturkorrektur

Status: Ordner, Namespaces und Sichtbarkeit umgesetzt.

## Neue Infrastructure-Struktur

```text
TKingEngine.Infrastructure/Configuration/
├── Loader/
│   └── ConfigLoader.cs
├── Parser/
│   └── IConfigurationParser.cs
├── Writer/
│   └── IConfigurationWriter.cs
├── Sources/
│   ├── ConfigurationSource.cs
│   ├── IConfigurationSourceReader.cs
│   └── FileConfigurationSourceReader.cs
├── Models/
│   ├── ConfigurationDocument.cs
│   └── ConfigurationValue.cs
├── Formats/
│   └── Toml/
│       ├── TomlConfigurationParser.cs
│       └── TomlConfigurationWriter.cs
└── InfrastructureConfigurationVisibility.cs
```

Die Namespace-Struktur entspricht den Ordnern:

- `TKingEngine.Infrastructure.Configuration.Loader`
- `TKingEngine.Infrastructure.Configuration.Parser`
- `TKingEngine.Infrastructure.Configuration.Writer`
- `TKingEngine.Infrastructure.Configuration.Sources`
- `TKingEngine.Infrastructure.Configuration.Models`
- `TKingEngine.Infrastructure.Configuration.Formats.Toml`

TOML ist damit ein Format unter `Formats`, nicht der Root der Configuration-
Infrastructure.

## Neue Composition-Struktur

```text
TKingEngine.Composition/Configuration/
├── Adapter/
│   └── ConfigurationDataAdapter.cs
├── Registry/
│   └── ConfigurationSourceRegistry.cs
├── Registration/
│   └── ConfigurationFileRegistration.cs
└── Results/
    └── ConfigurationLoadResult.cs
```

Die Configuration-Composition verwendet passende Namespaces:

- `TKingEngine.Composition.Configuration.Adapter`
- `TKingEngine.Composition.Configuration.Registry`
- `TKingEngine.Composition.Configuration.Registration`
- `TKingEngine.Composition.Configuration.Results`

`LoadedConfigurationSources` wurde in `ConfigurationLoadResult` umbenannt.
Der Typ ist tatsächlich ein unveraenderliches Ergebnisobjekt des Ladevorgangs,
keine Registry und kein Runtime State. Die geladenen Eintraege bleiben intern.

## Sichtbarkeit

Die technischen Configuration-Typen sind jetzt `internal`:

- Loader
- Parser- und Writer-Interfaces
- Source-Reader und Source-Modell
- formatunabhaengige Models
- TOML-Parser und TOML-Writer
- Composition-Registration und Registry-Typen
- Configuration-Adapter und Load-Result

Die interne Infrastructure-Sichtbarkeit fuer Composition wird ueber ein
gezieltes `InternalsVisibleTo`-Assembly-Attribut hergestellt. Es wurde keine
neue öffentliche Configuration-API geschaffen.

`TKE.API` bleibt frei von Infrastructure-, TOML- und Parser-Typen.

## Internal-Bruecke

`TKE.Internal.Configuration.ConfigurationData` bleibt die interne Übergabeform
zwischen Composition und Modulen. Composition konvertiert die technischen
Infrastructure-Models in dieses formatneutrale interne Datenobjekt. Module
sehen nur `ConfigurationData` und verarbeiten sie in `Config()`.

Die vorhandene Beziehung `InternalsVisibleTo(TKingEngine.Composition)` in
`TKE.Internal.csproj` ist keine `TKE.Internal -> TKE.Composition`
`ProjectReference`. Sie macht lediglich interne Typen fuer Composition
sichtbar. `TKE.Internal` referenziert Composition nicht.

Eine neue `TKE.Internal -> TKE.Infrastructure`-Abhaengigkeit wurde bewusst
nicht eingefuehrt. Infrastructure referenziert bereits Internal; eine solche
ProjectReference wuerde einen Zyklus erzeugen. Die technische Source-
Orchestrierung bleibt daher an der Composition-Infrastructure-Grenze, waehrend
die Module vollstaendig von Infrastructure entkoppelt sind.

## Builder-Einordnung

`GameCompositionBuilder.cs` und `GameRuntimeBuilder.cs` bleiben physisch und
assemblieseitig in `TKE.Root` unter `Engine/Composition`.

Ihre primaere Verantwortung ist die konkrete Root-Orchestrierung: Beide
referenzieren `TKingEngine.Root.Engine.Modules` und Core-Lifecycle-Typen. Eine
Verschiebung in die Composition-Assembly waere ohne eine neue
`TKE.Composition -> TKE.Root`-ProjectReference nicht kompilierbar und wuerde
die Schichtgrenze umkehren. Da ProjectReferences in diesem Nachtrag nicht
veraendert werden duerfen, ist diese Platzierung eine bewusst dokumentierte
Ausnahme. Die generischen Composition-Vertraege und Game-Runtime-Typen liegen
bereits in `TKE.Composition`.

## Projektabhängigkeiten

In diesem Nachtrag wurden keine `.csproj`-Dateien und keine ProjectReference-
oder PackageReference-Eintraege geaendert. Die bereits vorhandenen
Projektbeziehungen wurden nur analysiert und fuer die Platzierungsentscheidung
beruecksichtigt.

## Ergebnis

- Configuration ist nach technischer Verantwortung strukturiert.
- TOML liegt unter `Formats.Toml`.
- Loader, Parser, Writer, Sources und Models sind getrennt.
- Composition Configuration ist in Adapter, Registry, Registration und Result
  gegliedert.
- Technische Typen sind nicht mehr unnoetig public.
- Module konsumieren keine Infrastructure-Configuration-Typen.
- GameInstance-, GameContext- und Registry-Typen liegen in Composition.
- Lifecycle-Reihenfolge und Ownership bleiben unveraendert.
