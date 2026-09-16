# Phase 1 - Configuration und Settings Architektur

Status: Architekturentscheidung fuer Phase 1

Diese Entscheidung beschreibt die fachlichen Grenzen fuer Configuration, Settings
und Runtime State. Sie fuehrt bewusst keinen Datei-Loader, kein TOML und keinen
zentralen Configuration Store ein.

## 1. Begriffe

### Config

Config ist unveraenderbare Aufbau- und Zusammensetzungsinformation. Sie wird
benoetigt, um ein System oder eine Komponente auszuwaehlen, zu erzeugen oder zu
verdrahten. Eine Aenderung erfordert mindestens den Neuaufbau der betroffenen
Komponente.

Beispiele in TKE:

- Auswahl eines Graphics-, Window- oder Input-Backends
- Auswahl konkreter Backend-Adapter
- Aktivierung von Input-Geraeteklassen, wenn diese beim Start erzeugt werden
- Game-Anforderungen, die die Modul-Komposition bestimmen

Config ist nach der Kompositionsphase nicht als frei veraenderbare Runtime-
Eigenschaft zu behandeln.

### Settings

Settings sind kontrollierbare Eigenschaften eines bereits laufenden Systems.
Sie koennen beim Start geladen und danach veraendert werden. Der Ladezeitpunkt
entscheidet nicht ueber die Kategorie.

Beispiele:

- Fensterbreite und -hoehe, sofern Resize unterstuetzt wird
- Fullscreen und Borderless, sofern der Backend-Wechsel zur Laufzeit moeglich ist
- VSync, sofern der aktive Graphics-Backend diese Aenderung erlaubt
- Camera InvertX, InvertY und Mouse Sensitivity

Ein Setting darf initial fuer den Aufbau verwendet werden. Der Vertrag muss
jedoch ausdruecken, ob und wie die laufende Komponente bei einer Aenderung
aktualisiert wird. Ein `set` auf einem Datenobjekt allein ist noch keine
Runtime-Unterstuetzung.

### Runtime State

Runtime State ist der momentan beobachtete, transiente Zustand. Er ist weder
Config noch Setting und wird nicht aus einer externen Configuration-Datei
definiert.

Beispiele:

- aktuelle Window- und Framebuffer-Extents
- aktuelle Mausposition und MouseDelta
- aktuelle und vorherige Tasten- oder Button-Zustaende
- aktueller Frame und Frame-Zeit
- Engine-, Window- und Game-Lifecycle-Zustand

## 2. Bestand

### Zentrale EngineConfig

`TKingEngine.Root/Engine/Config/EngineConfig.cs` ist aktuell ein Root-DTO, das
fachlich unterschiedliche Werte buendelt und konkrete Infrastructure-Typen
kennt. Es enthaelt:

| Aktueller Wert | Tatsächliche Bedeutung | Zielkategorie | Besitzer |
| --- | --- | --- | --- |
| `GraphicsSettings` | Auswahl eines konkreten Graphics-Backends | Engine Config | Graphics-Komposition/TKE |
| `GraphicsConfig.VSync` | Presentation-Verhalten; nicht zwingend build-only | Engine Setting, sofern runtime-faehig | Graphics-Modul |
| `WindowSettings` | Auswahl eines konkreten Window-Backends | Engine Config | Window-Komposition/TKE |
| `WindowConfig.Title` | initialer Fenstertitel; spaeter moeglicherweise aenderbar | initiales Setting | Window-Modul |
| `WindowConfig.Width`, `Height` | angeforderte initiale Groesse; aktuelle Groesse entsteht spaeter | initiales Setting plus Runtime State | Window-Modul |
| `WindowConfig.Resizable` | Fenstereigenschaft; Backend kann dies ggf. nur beim Aufbau setzen | Config oder Setting, je nach Backend-Vertrag | Window-Modul |
| `WindowConfig.Fullscreen` | Praesentationseigenschaft | Setting, wenn runtime-faehig | Window-Modul |
| `WindowConfig.Borderless` | Praesentationseigenschaft | Setting, wenn runtime-faehig | Window-Modul |
| `CursorSettings` | Auswahl eines konkreten Cursor-Backends | Engine Config | Cursor-Komposition/TKE |
| `InputSettings` | Auswahl eines konkreten Input-Backends | Engine Config | Input-Komposition/TKE |
| `InputConfig.EnableKeyboard/Mouse/Gamepad` | entscheidet, welche Geraete erzeugt werden | Engine Config | Input-Modul |

Die Namen sind damit teilweise semantisch vertauscht: Die abstrakten
`*Settings`-Basistypen in `TKingEngine.Internal` sind Backend-Auswahl-Contracts
und somit Config. `WindowConfig` und `GraphicsConfig` enthalten dagegen
ueberwiegend Settings. Eine mechanische Umbenennung aller Typen waere deshalb
nicht korrekt.

### GameConfig

`TKingEngine.API.Core.Game.GameConfig` ist bereits instanzlokal und vom Engine-
Config getrennt. `Requirements` ist Kompositionsinput fuer TKE und damit Game-
Config mit einer bewusst von TKE ausgewerteten Schnittstellenbedeutung.
`CameraInput` gehoert fachlich dem Game. Invertierung ist ein Setting; es wird
aktuell als immutable Initialwert uebergeben. Eine spaetere mutable Settings-
Definition muss daher im Game/API-Besitz liegen, nicht in `EngineConfig`.

Game-spezifische Werte wie Welt-, Chunk- oder Gameplay-Konfiguration duerfen
nicht in TKE-Typen aufgenommen werden.

### Bestehender Runtime State

Die bestehende Struktur trennt Runtime State im Wesentlichen korrekt:

- `TKingEngine.Modules.Input.State.*` haelt Keyboard-, Mouse-, Gamepad- und
  Axis-Zustaende. `MousePosition`, `MouseDelta`, Button-Zustaende und Frame-
  Uebergaenge sind Runtime State.
- `IWindow.ClientExtent` und `FramebufferExtent` beschreiben den tatsaechlich
  vorliegenden Window-Zustand. Sie sind nicht `WindowConfig.Width/Height`.
- `FrameContext` beschreibt Frame-Daten und ist Runtime State.
- `EngineState` und `WindowState` beschreiben Lifecycle State.

Es gibt in diesen Klassen keine erkannte Vermischung, die in Phase 1 eine neue
Abstraktion rechtfertigt. Die Namen `*State` sind hier sachgerecht.

## 3. Zielstruktur

Die zentrale `EngineConfig` wird nicht als dauerhaftes fachliches Sammelobjekt
weiterentwickelt. Sie bleibt bis zur schrittweisen Migration ein
Kompositions-DTO, damit der bestehende Bootstrap- und Modul-Lifecycle stabil
bleibt.

Die fachliche Zielstruktur ist:

```text
TKE.Root / Composition
  Engine composition input
    Window backend selection
    Graphics backend selection
    Input backend selection
    Cursor backend selection
    Input device creation options

WindowModule
  Window settings
  Window runtime state

GraphicsModule
  Graphics settings
  Graphics runtime state

InputModule
  Input settings
  Input runtime state

Game
  GameConfig
  Game-owned settings
  Game runtime state

Mod
  Mod-owned config and settings (later)
  Mod runtime state (later)
```

Die konkrete Migration soll pro Modul erfolgen. Dabei werden Backend-Auswahl-
Contracts in Config-Namen ueberfuehrt, waehrend echte laufzeitveraenderbare
Werte in Settings-Typen des jeweiligen Moduls uebergehen. Der Root soll danach
nicht mehr alle Modulwerte fachlich kennen, sondern nur noch die fuer die
Komposition erforderlichen Inputs weiterreichen.

Es wird kein `EngineSettings`-Sammelobjekt als Ersatz-God-Class eingefuehrt.

## 4. Verantwortungsgrenzen

### TKE

- initiiert Configuration fuer den Engine-Aufbau
- stellt Engine-Config den Engine-Modulen bereit
- orchestriert Build, Config, Register, Wire, Validate, Activate, Runtime und
  Dispose
- kennt die technischen Registrierungs- und Kompositionsanforderungen
- kennt nicht die fachliche Bedeutung von Game- oder Mod-Werten

### Engine Modules

- besitzen und verarbeiten nur ihre eigene relevante Engine Config/Settings
- verarbeiten ihre Config in `Config()`
- erstellen und verdrahten Komponenten erst in den dafuer vorgesehenen Phasen
- besitzen ihren Runtime State
- greifen fuer Abhaengigkeiten ueber bestehende Context-/Service-Vertraege zu

Ein WindowModule soll daher nicht die gesamte EngineConfig als Abhaengigkeit
erhalten. Die aktuelle Uebergabe einzelner Werte im `GameCompositionBuilder`
ist bereits naeher am Ziel als eine Uebergabe des Sammelobjekts.

### Game

- definiert und besitzt `GameConfig` und eigene Settings
- darf beliebige game-spezifische Bereiche definieren
- liefert TKE nur die fuer Komposition und Game-Lifecycle erforderlichen
  Informationen

### Mod

- definiert spaeter eigene Config- und Settings-Typen
- besitzt die fachliche Bedeutung und Validierung dieser Werte
- wird nicht durch TKE-Engine-Config-Typen modelliert

### TKE.Infrastructure

- stellt spaeter Dateizugriff, Parser und Loader bereit
- kennt technische Formate wie TOML, nicht die fachliche Bedeutung von Game- oder
  Mod-Konfiguration
- liefert typisierte Daten an den jeweiligen Besitzer bzw. den von TKE
  initiierten Ladeprozess

In Phase 1 gibt es bewusst keinen Loader und keinen Parser.

## 5. Lifecycle-Entscheidung

Die bestehende Reihenfolge bleibt unveraendert:

```text
Build -> Config -> Register -> Wire -> Validate -> Activate -> Runtime -> Dispose
```

`Config()` bedeutet: Das Modul uebernimmt und verarbeitet seine Configuration.
Das bedeutet nicht, dass dort bereits Window, Graphics-Backend oder andere
Runtime-Komponenten erzeugt werden. Erstellung und Zusammensetzung bleiben in
`Build()` beziehungsweise `Wire()`/`Activate()` gemaess der jeweiligen
Modulverantwortung.

Die aktuelle Implementierung uebergibt Config bereits im Modul-Konstruktor und
verwendet Teile davon in `Wire()` beziehungsweise `Activate()`. Das ist fuer
Phase 1 kompatibel, sollte aber in der Modul-Migration so ausgerichtet werden,
dass `Config()` die fachliche Uebernahme/Validierung protokolliert und

## 6. Notwendige Aenderungen in dieser Phase

Es werden keine laufzeitveraendernden Typmigrationen vorgenommen. Insbesondere
werden nicht gleichzeitig Resolver, Backend-Klassen, Modul-Signaturen und
Bootstrap umbenannt. Das waere eine Phase-2-Migration und wuerde die noch nicht
vorhandene Ladeinfrastruktur vorwegnehmen.

Fuer Phase 1 sind notwendig:

1. Diese Begriffs- und Architekturentscheidung als verbindliche Grundlage.
2. Keine neuen globalen Config-/Settings-Manager, Singletons oder Services.
3. Keine TOML-, Parser-, File-Watcher- oder Hot-Reload-Implementierung.
4. Bei kuenftigen Aenderungen keine neuen Werte in `EngineConfig` aufnehmen,
   wenn sie einem Game, Mod oder einzelnen Modul gehoeren.
5. Bei der Phase-2-Migration zuerst die fachlichen Typen pro Besitzer bilden,
   dann die Composition-Root-Signaturen anpassen.

Damit ist die minimale Codeaenderung in Phase 1: keine Verhaltensaenderung.
Die bestehende `EngineConfig` bleibt als bewusst temporaeres Root-Kompositions-
DTO bestehen; sie wird nicht um weitere Settings erweitert.

## 7. Dateien und Klassen fuer spaetere Migration

### Anpassen beziehungsweise aufteilen

- `TKingEngine.Root/Engine/Config/EngineConfig.cs`: schrittweise auf reine
  Engine-Kompositionsdaten reduzieren und anschliessend aufteilen.
- `TKingEngine.Internal/Window/Config/WindowConfig.cs`: echte Window Settings
  von initialen Aufbauparametern trennen.
- `TKingEngine.Internal/Graphics/Config/GraphicsConfig.cs`: `VSync` als
  Graphics Setting modellieren, sofern Runtime-Aenderung unterstuetzt wird.
- `TKingEngine.Internal/*/Settings/*Settings.cs`: Backend-Auswahl semantisch
  als Config benennen; nicht mit Settings-Werten vermischen.
- `TKingEngine.Root/Engine/Composition/GameCompositionBuilder.cs`: nur
  modulspezifische Inputs weitergeben; keine fachliche Game-/Mod-Config
  interpretieren.
- `WindowModule`, `GraphicsModule`, `InputModule`, `CursorModule`: jeweils nur
  den eigenen Config-/Settings-Vertrag verarbeiten.

### Beibehalten

- `GameConfig` als gameinstanzlokaler Besitzer.
- `*State`-Klassen und `FrameContext` als Runtime-State-Strukturen.
- bestehende Lifecycle- und Disposal-Reihenfolge.

### Nicht erstellen

- `ConfigManager`, `SettingsManager`, `ConfigurationModule`
- globaler Configuration Store oder Service Locator
- universelle `IConfig`-/`ISettings`-Marker ohne fachliche Verantwortung
- TOML- und Loader-Code in dieser Phase

## 8. Risiken und Folgeentscheidungen

- Nicht jede initiale Window-Eigenschaft ist automatisch runtime-faehig. Der
  Backend-Vertrag muss spaeter festlegen, ob eine Setting-Aenderung angewendet,
  abgelehnt oder einen kontrollierten Neuaufbau ausloest.
- `VSync` liegt aktuell am Window-Backend-Pfad, ist fachlich aber Graphics-
  Presentation. Die spaetere Aufteilung darf die Graphics-Grenze nicht von
  Window-Infrastruktur abhaengig machen.
- `GameConfig` ist aktuell immutable. Fuer mutable Game Settings muss ein
  eigener Game-Besitzer-Vertrag entstehen; `init` darf nicht als Beweis fuer
  Runtime-Mutabilitaet gelten.
- Mehrere `GameInstance` koennen unterschiedliche GameConfig besitzen, waehrend
  Engine-Backend-Config derzeit geteilt wird. Phase 2 muss die Lebensdauer und
  den Geltungsbereich jeder Engine-Config explizit festlegen.
- Mod-Config braucht spaeter Namespaces, Identitaet, Versionierung, Defaults,
  Validierung und Fehlerbehandlung. Diese Entscheidungen werden nicht durch
  Phase 1 vorweggenommen.
- Loader muessen zwischen Engine-, Game- und Mod-Besitz unterscheiden, ohne die
  Infrastructure mit fachlicher Interpretation zu belasten.

## Ergebnis

Phase 1 legt fest: Config beschreibt Aufbau, Settings beschreiben veraenderbare
Eigenschaften und Runtime State beschreibt den aktuellen transienten Zustand.
TKE initiiert Configuration, besitzt aber nicht automatisch Game- oder
Mod-Konfiguration. Die bestehende Lifecycle-Architektur bleibt erhalten. Die
erste Implementierungsschicht fuer Phase 2 ist eine modulweise Aufteilung der
aktuellen, semantisch vermischten Typen; sie ist keine TOML- oder Loader-Aufgabe.
