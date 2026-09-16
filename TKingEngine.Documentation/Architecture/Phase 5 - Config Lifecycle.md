# Phase 5 - Config-Lifecycle

Status: Configuration-Quellen werden vor dem Modul-Config-Schritt geladen.

## Startup-Ablauf

`EngineBootstrap.Build(...)` führt jetzt diesen Ablauf aus:

```text
GameConfig.ProjectRootPath
    -> Composition.ConfigurationSourceRegistry.Register
    -> Composition lädt vorhandene Quellen über ConfigLoader
    -> GameCompositionBuilder
        -> RegisterModules
        -> RegisterServices
        -> RunBuildPhase
        -> RunConfigPhase
        -> RunWirePhase
        -> RunValidatePhase
    -> Runtime-Aufbau
    -> Activate
```

Fehlende Quellen werden gemaess Phase 2 uebersprungen. Vorhandene Dateien
werden mit dem TOML-Standardparser geladen. Parser- und Dateifehler verlassen
den Bootstrap-Aufruf und verhindern den Startup kontrolliert, bevor die
Komposition fortgesetzt wird.

## Config und Wire

Die Module Window, Graphics und Input erhalten ihre fuer Engine bestimmten
`ConfigurationDocument`-Quellen bei der Komposition. In `Config()` uebernehmen
sie deren Root-Tables in modulinterne Felder. `Config()` erzeugt keine Window-,
Backend- oder Runtime-Instanzen.

Die bestehende Aufteilung bleibt erhalten:

- `Build()` erstellt die plattformneutralen Modulmanager und Facades, die der
  bestehende Modulvertrag fuer den weiteren Aufbau benoetigt.
- `Config()` uebernimmt Configuration-Daten.
- `Register()` beziehungsweise der bestehende Service-Registrierungsschritt
  stellt Backend-Factories bereit.
- `Wire()` loest Abhaengigkeiten auf und komponiert die konkreten Objekte.
- `Validate()` prueft den komponierten Zustand.
- `Activate()` initialisiert externe Backend-Ressourcen und Runtime-Gerate.

Es wurde kein `ConfigurationModule`, `ConfigManager` oder globaler Config-
Service eingefuehrt.

## Engine Config

`EngineConfig` bleibt in dieser Phase als bestehendes Root-Kompositions-DTO
erhalten. Es wurde nicht um eine Dokument- oder Loader-Verantwortung erweitert.
Die geladenen neutralen Dokumente werden separat transportiert. Eine weitere
Verbreiterung von `EngineConfig` ist fuer Phase 6 nicht vorgesehen; dort soll
die modulweise Aufteilung und das fachliche Binding entschieden werden.

## Game Config

`GameConfig` bleibt instanzlokal und wird weiterhin an `IGameConfigurable`
uebergeben. Die Game-Datei wird technisch mitregistriert und geladen, aber TKE
interpretiert deren Sections oder Werte nicht. Die geladenen Game-Daten werden
nicht in Window-, Graphics- oder andere Engine-Typen gebunden.

Damit bleibt die fachliche Game-Configuration beim Game. Ein konkreter Vertrag
fuer die Bereitstellung formatneutraler Game-Daten an beliebige Game-Besitzer
ist eine offene Phase-6-Entscheidung und wird hier nicht durch eine neue API-
Abstraktion vorweggenommen.

## Runtime State

Die geladenen Configuration-Dokumente sind Startup-Daten. Sie ersetzen nicht
Runtime State. Window-Extents, Input-Zustaende, Frame-Daten und aktive Backend-
Zustaende bleiben in den bestehenden State-/Facade-/Manager-Strukturen.

Eine Aenderung eines Runtime-Zustands schreibt nicht zurueck in die geladene
Configuration. Runtime-Settings-Anwendung und Persistence sind nicht Teil
dieser Phase.

## Dateien und Klassen

Neu:

- `TKingEngine.Root/Engine/Configuration/LoadedConfigurationSources.cs`

Angepasst:

- `EngineBootstrap`: registriert und laedt vorhandene Configuration-Quellen
  vor dem Modul-Lifecycle
- `ConfigurationSourceRegistry`: bietet das Laden vorhandener Quellen an
- `GameCompositionBuilder`: reicht Engine-Dokumente modulspezifisch weiter
- `WindowModule`, `GraphicsModule`, `InputModule`, `CursorModule`: uebernehmen
  interne Configuration-Daten in `Config()`

Nicht entfernt:

- `EngineConfig`
- bestehende Modul-Lifecycle-Vertraege
- `ConfigLoader` und TOML-Adapter

## Offene Punkte fuer Phase 6

- Aufteilung des bisherigen `EngineConfig`-DTOs in modulbesitzende Werte
- verbindliches Schema der Engine-TOML-Sections
- Binding neutraler Werte auf fachliche Modul-Config-Typen
- Bereitstellung der Game-Configuration an Game-Besitzer ohne TOML-Leak
- Validierung von Sections und fehlenden Werten
- Defaults und Merge-Policy
- Runtime-Anwendung von Settings
