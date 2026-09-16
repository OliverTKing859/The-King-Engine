# Phase 7 - Game Config

Status: Game.toml wird geladen und formatneutral an das Game uebergeben.

## Game Config

CyA besitzt jetzt:

```text
CyA/Source/Configuration/
├── CyAConfig.cs
└── WorldConfig.cs
```

Die Game-Datei enthaelt:

```toml
[world]
chunk_distance = 16
```

`chunk_distance` wird ausschliesslich in `CyAConfig.From(...)` interpretiert
und in `WorldConfig.ChunkDistance` uebernommen. TKE kennt weder `world` noch
`chunk_distance` und enthaelt keine `CyAConfig`-, `WorldConfig`- oder
`ChunkDistance`-Typen.

## Boundary

Die API enthaelt zwei neutrale Game-Vertraege:

- `IGameConfiguration`: formatneutrale Section-/Key-Abfrage
- `IGameConfigurationConsumer`: optionaler Hook fuer Games, die Game Config
  interpretieren

Diese Vertraege enthalten keine TOML-, Loader-, Source- oder Infrastructure-
Typen. CyA implementiert `IGameConfigurationConsumer`; die fachliche Struktur
bleibt in CyA.

## Datenfluss

```text
Config/Game.toml
    -> ConfigurationSourceRegistry
    -> ConfigLoader / TOML-Parser
    -> ConfigurationDocument
    -> Composition.ConfigurationDataAdapter
    -> Internal.ConfigurationData
    -> IGameConfiguration
    -> CyAGame.Configure(IGameConfiguration)
    -> CyAConfig
    -> WorldConfig
```

Das Game laedt keine Datei und kennt keinen `ConfigLoader`, keinen TOML-Parser
und keine `ConfigurationSourceRegistry`.

## Lifecycle

Die Game Config wird beim Bootstrap zusammen mit den Engine-Quellen geladen.
Die vorhandene Game-Initialisierungsphase uebergibt die neutralen Game-Daten an
`IGameConfigurationConsumer`, bevor `IGame.Initialize(...)` aufgerufen wird.

```text
Build
  -> Config-Quellen laden
  -> Engine-/Game-Daten vorbereiten
  -> Module Build
  -> Module Config
  -> Wire
  -> Validate
  -> Activate
  -> Game Config Consumer
  -> Game Initialize
  -> Runtime
```

Die Game-Config-Erzeugung erstellt keine Engine-Runtime-Objekte. Die bestehende
Trennung von `Config()` und `Wire()` bleibt erhalten.

## Ownership

### TKE

- registriert `Config/Game.toml`
- initiiert Laden und Parsen
- stellt formatneutrale Daten bereit
- kennt nicht die Bedeutung der Game-Sections und Keys

### CyA

- besitzt `CyAConfig`
- besitzt `WorldConfig`
- definiert Defaults und Interpretation von `world.chunk_distance`
- entscheidet, welche Game-Systeme den Wert verwenden

### Nicht in TKE

- World
- Chunk
- Biome
- Terrain
- Voxel
- `CyAConfig`
- `WorldConfig`
- `ChunkDistance`

## Abhaengigkeiten

In Phase 7 wurden keine `.csproj`-, ProjectReference- oder PackageReference-
Aenderungen vorgenommen. Die bestehende Projektstruktur wird verwendet.

`TKE.API` stellt nur die neutralen Game-Grenzvertraege bereit und bleibt frei
von TOML und Infrastructure-Implementierungen. CyA verwendet nur API-
Vertraege sowie eigene Configuration-Typen.

## Settings und Folgephasen

`Config/Settings/Game.toml` wird in dieser Phase nicht verarbeitet. Settings,
Persistence, Hot Reload, File Watcher, Mod Config und Runtime Editing bleiben
fuer Phase 8 oder spaetere Phasen offen.

## Verifikation

- `Game.toml` wird in das CyA-Output-Verzeichnis kopiert.
- TKE- und CyA-Code enthalten keine technischen Loader-/TOML-Abhaengigkeiten
  auf der Game-Seite.
- TKE-Code enthaelt keine CyA- oder World-Configuration-Begriffe.
- `dotnet build TKingEngine.Root/TKingEngine.Root.csproj --no-restore` erfolgreich.
- `dotnet build CyA/CyA.csproj --no-restore` erfolgreich.
