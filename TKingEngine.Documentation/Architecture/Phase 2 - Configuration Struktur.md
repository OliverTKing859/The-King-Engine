# Phase 2 - Configuration-Struktur

Status: Struktur und Ownership etabliert; technische Dateinterpretation folgt
in einer spaeteren Phase.

## Zielstruktur

Ein Game-Projekt besitzt den Configuration-Root:

```text
CyA/
└── Config/
    ├── Engine.toml
    ├── Game.toml
    └── Settings/
        ├── Engine.toml
        └── Game.toml
```

Die vier Dateien sind eigenstaendige Quellen. `Config` und `Settings` werden
nicht zusammengelegt. `Engine` und `Game` werden nicht in einer gemeinsamen
Datei vermischt.

Die Dateien in `CyA/Config` sind in dieser Phase strukturelle Platzhalter. TKE
liest oder parst deren Inhalt noch nicht.

## Pfad und Ownership

`GameConfig.ProjectRootPath` ist der Einstiegspunkt fuer eine GameInstance.
Der Host bzw. das Game kann den Pfad explizit setzen. Der Default ist
`AppContext.BaseDirectory`, damit die bestehende deployte CyA-Struktur ohne
neue globale Pfadannahme funktioniert.

TKE bildet daraus den Config-Root:

```text
<ProjectRootPath>/Config/
```

Es gibt keinen absoluten globalen Engine-Pfad. Jede GameInstance kann ihren
eigenen Projektpfad registrieren. Die bestehende Asset-Aufloesung bleibt
unveraendert; sie nutzt weiterhin ihren vorhandenen Asset-Root. Configuration
und Assets teilen die Idee eines Game-Projektpfads, aber es wird keine zweite
Asset-Architektur eingefuehrt.

## Registrierung

`ConfigurationSourceRegistry` liegt im Root und wird pro Bootstrap-/Runtime-
Aufbau erzeugt. Er registriert genau diese vier Kombinationen:

| Owner | Bereich | Quelle |
| --- | --- | --- |
| Engine | Config | `Config/Engine.toml` |
| Game | Config | `Config/Game.toml` |
| Engine | Settings | `Config/Settings/Engine.toml` |
| Game | Settings | `Config/Settings/Game.toml` |

Jede Registrierung enthaelt:

- `ConfigurationOwner`: `Engine` oder `Game`
- `ConfigurationKind`: `Config` oder `Settings`
- aufgeloesten Dateipfad
- `Exists` als explizite Verfuegbarkeitsinformation

Die Registrierung ist keine Registry fuer geladene Werte und kein globaler
Store. Sie kennt weder TOML-Syntax noch fachliche Game-Felder.

## Ablauf im Lifecycle

Die Registrierung erfolgt im `EngineBootstrap`, bevor der bestehende
`GameCompositionBuilder` die Module vorbereitet:

```text
Build
  -> ProjectRootPath entgegennehmen
  -> vier Quellen registrieren
  -> Config
  -> Register
  -> Wire
  -> Validate
  -> Activate
  -> Runtime
```

Die aktuelle Modulreihenfolge und Disposal-Reihenfolge bleiben unveraendert.
Es findet in Phase 2 kein Inhaltstransport in Modul-Config-Objekte statt.

## Fehlende Dateien

Das Verhalten ist je Quelle bewusst nicht fatal:

- Engine Config fehlt: TKE darf mit den fachlichen Engine-Defaults starten.
- Game Config fehlt: Das Game darf mit seinen eigenen Defaults starten.
- Engine Settings fehlen: TKE verwendet die Settings-Defaults der jeweiligen
  Module.
- Game Settings fehlen: Das Game verwendet seine eigenen Settings-Defaults.

Die Quelle bleibt dennoch registriert und `Exists` ist `false`. Dadurch wird
kein Fehler verschluckt und ein spaeterer Loader kann anhand der Quelle und
der Owner-/Kind-Kombination eine explizite Policy anwenden. Ein nicht
angegebener oder leerer `ProjectRootPath` ist dagegen ein Eingabefehler und
wird bei der Registrierung abgelehnt.

Defaults gehoeren zum fachlichen Besitzer:

- Window-Defaults zum Window-Modul
- Graphics-Defaults zum Graphics-Modul
- Input-Defaults zum Input-Modul
- Game-Defaults zum Game
- spaeter Mod-Defaults zum jeweiligen Mod

Sie werden in Phase 2 nicht aus `EngineConfig` herausmigriert.

## Verantwortlichkeiten

### TKE

- kennt den Einstiegspunkt `ProjectRootPath`
- registriert die vier Quellen
- unterscheidet Owner und Bereich
- wird spaeter den Ladeprozess orchestrieren
- interpretiert keine Game- oder Mod-Felder

### Game

- besitzt `Config/Game.toml` und `Config/Settings/Game.toml`
- definiert die fachliche Bedeutung und Defaults seiner Werte
- kann den Projektroot beim Erzeugen einer GameInstance vorgeben

### Engine und Module

- TKE besitzt die Engine-Quellen
- Module verwenden spaeter nur ihren eigenen fachlichen Ausschnitt
- kein Modul erhaelt die gesamte Quellenregistrierung als Fachobjekt

### Infrastructure

Die bestehende Asset-Infrastruktur bleibt fuer Assets zustaendig. Eine kuenftige
Configuration-Infrastruktur gehoert unter `TKE.Infrastructure.Configuration`
und darf die registrierten Quellen technisch laden/parsen, aber keine Game-
oder Mod-Bedeutung erfinden.

## Bewusst nicht enthalten

- TOML-, JSON- oder YAML-Parser
- Configuration- oder Settings-Manager
- ConfigurationModule oder globaler Singleton Store
- Hot Reload, File Watcher und Settings-Persistence
- Mod-Configuration
- Runtime-Settings-Verhalten

## Dateien und Klassen

Geaendert:

- `TKingEngine.API/Core/Game/GameConfig.cs`: optionaler Game-Projektroot
- `TKingEngine.Root/Engine/EngineBootstrap.cs`: per-Runtime-Registrierung
- `TKingEngine.Root/Engine/Composition/GameCompositionBuilder.cs`: Annahme
  der Quellenregistrierung
- `CyA/CyA.csproj`: Config-Dateien werden wie Assets ins Output kopiert

Neu:

- `TKingEngine.Root/Engine/Configuration/ConfigurationFileRegistration.cs`
- `TKingEngine.Root/Engine/Configuration/ConfigurationSourceRegistry.cs`
- vier Dateien unter `CyA/Config`
- dieser Architekturbericht

Entfernt: keine Dateien.

## Spaetere Phasen

Die naechsten Entscheidungen betreffen den Loader-Vertrag, Parser-Auswahl,
Mapping auf besitzerspezifische Typen, Default-Merge, Validierung und die
Bereitstellung der Game-Config. Diese Punkte werden nicht durch die reine
Quellenregistrierung vorweggenommen.
