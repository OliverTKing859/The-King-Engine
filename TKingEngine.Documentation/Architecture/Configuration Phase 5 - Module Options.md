# Configuration Phase 5 - Module Options

## Ergebnis

Die fachlichen Options-Grenzen wurden für die tatsächlich vorhandenen Window-,
Input- und Graphics-Verantwortungen vorbereitet:

```text
TKingEngine.Modules.Window.Options
├── WindowConfig
└── WindowSettings

TKingEngine.Modules.Input.Options
└── InputConfig

TKingEngine.Modules.Graphics.Options
├── GraphicsConfig
└── GraphicsSettings
```

Die neuen Typen sind intern und enthalten keine TOML-, Parser-, Writer-, File-
oder Runtime-Reload-Abhängigkeiten.

## Ownership

### Window

`WindowConfig` besitzt den initialen Window-Titel. Der Default `"Game"` liegt
damit fachlich im Window-Modul.

`WindowSettings` besitzt die veränderbaren Window-Werte:

- `Width`
- `Height`
- `Mode`
- `Resizable`

### Input

`InputConfig` besitzt die physischen Device-Erzeugungsflags:

- `EnableKeyboard`
- `EnableMouse`
- `EnableGamepad`

Aktuell gibt es im Repository keine konkrete runtime-veränderbare Input-
Einstellung. Deshalb wurde kein künstlicher leerer `InputSettings`-Typ angelegt.
Die vorhandene `Internal.Input.Backend.Settings.InputSettings`-Basisklasse ist
eine Backend-Erweiterungsgrenze und kein fachlicher Input-Settings-Vertrag.

### Graphics

`GraphicsConfig.Backend` beschreibt die strukturelle Backend-Auswahl während der
Composition.

`GraphicsSettings.VSync` beschreibt die Graphics-Präsentationseinstellung. Die
aktuelle Runtime-Policy behandelt VSync als restartpflichtig; das ändert nichts

## Ownership-Tabelle

| Einstellung | Aktuelle Position | Aktuelle Verwendung | Zielmodul | Config/Settings | Begründung |
|---|---|---|---|---|---|
| `Title` | `Internal.Window.Config.WindowConfig` | `WindowModule.Wire()` erstellt damit `WindowCreationData` | Window | Config | initialer Fenstername und Modul-Fallback |
| `Width` | `Internal.Window.Config.WindowConfig` | Window-Erzeugung, Runtime-State, Diff und Writer | Window | Settings | Fenstergröße ist Teil des veränderbaren Window-Zustands |
| `Height` | `Internal.Window.Config.WindowConfig` | Window-Erzeugung, Runtime-State, Diff und Writer | Window | Settings | Fenstergröße ist Teil des veränderbaren Window-Zustands |
| `Mode` | `Internal.Window.Config.WindowConfig` | Window-Erzeugung, `RequestMode`, Diff und Apply | Window | Settings | Präsentationsmodus gehört dem Window-Modul |
| `Resizable` | `Internal.Window.Config.WindowConfig` | Window-Erzeugung, Diff und Writer | Window | Settings | Fensterverhalten gehört dem Window-Modul |
| `EnableKeyboard` | `Internal.Input.Backend.Config.InputConfig` und `Engine.toml` | `InputModule.Config()` und Device-Attachment | Input | Config | steuert physische Device-Erzeugung beim Startup |
| `EnableMouse` | `Internal.Input.Backend.Config.InputConfig` und `Engine.toml` | `InputModule.Config()` und Device-Attachment | Input | Config | steuert physische Device-Erzeugung beim Startup |
| `EnableGamepad` | `Internal.Input.Backend.Config.InputConfig` und `Engine.toml` | `InputModule.Config()` und Device-Attachment | Input | Config | steuert physische Device-Erzeugung beim Startup |
| `VSync` | `Internal.Graphics.Config.GraphicsConfig` | `GraphicsModule`, Export, Diff, Policy und Writer | Graphics | Settings | Präsentationsverhalten der Graphics-Pipeline |
| `Graphics.Backend` | `ConfigurationData` im Root | `GameCompositionBuilder.CreateGraphicsSettings()` | Graphics | Config | Backend-Auswahl ist Composition-/Strukturkonfiguration |
| `InvertX` | `CyASettings.Camera` | `CyAGame.UpdateCamera()` | Game, Camera offen | Settings | aktuell ausschließlich Game-seitig verwendet |
| `InvertY` | `CyASettings.Camera` | `CyAGame.UpdateCamera()` | Game, Camera offen | Settings | aktuelle fachliche Verwendung liegt im Game |
| `Sensitivity` | `CyASettings.Camera` | `CyAGame.UpdateCamera()` und Save-Validierung | Game, Camera offen | Settings | aktuell Game-owned; Camera-Modul verwendet den Wert nicht |
| `WindowTitle` | `GameConfig` | derzeit nicht in `WindowModule` verdrahtet | Game/Window offen | Config | Game liefert ihn, Window besitzt die tatsächliche Titelverwendung |

## Legacy-Definitionen und Abhängigkeitsgrenze

Die bestehenden Typen unter `TKE.Internal` konnten in dieser Phase nicht blind
verschoben werden:

```text
TKE.Infrastructure ──→ TKE.Internal.Window/Input/Graphics.Config
TKE.Graphics       ──→ TKE.Internal.Graphics.Config
TKE.Root           ──→ TKE.Internal + TKE.Modules
```

Ein direktes Verschieben dieser Typen nach `TKE.Modules` würde entweder:

- Infrastructure von fachlichen Modulen abhängig machen, oder
- einen Projektzyklus über `TKE.Modules → TKE.Graphics → TKE.Modules` erzeugen.

Deshalb bleiben die alten Typen als **Legacy-/Backend-Grenzen** zunächst bestehen.
Die neuen Modul-Options definieren die gewünschte fachliche Ownership und sind
noch nicht in den alten Loader-/Mapper-/Runtime-Pfad verdrahtet.

Das ist eine bewusste Migrationsgrenze, keine zweite aktive Runtime-
Configuration. Die spätere Adaptermigration muss die Daten zwischen fachlicher
Module-Option und technischem Backend-Vertrag auflösen.

## Warum keine `InputSettings`?

Die bekannten Input-Werte werden beim Startup gelesen und bestimmen die
physische Device-Erzeugung. Im aktuellen Code existiert kein Input-Wert, der
während der Runtime als eigener Settings-Zustand verändert wird.

Die vorhandene abstrakte `InputSettings`-Klasse beschreibt Backend-Provider-
Settings und enthält keine fachlichen Werte. Sie wurde daher nicht fälschlich in
`TKE.Modules.Input.Options` umbenannt.

## Kamera und Game-Settings

`CyASettings.Camera` enthält:

- `InvertX`
- `InvertY`
- `Sensitivity`

Diese Werte werden derzeit nur von `CyAGame` gelesen und verändert. Das
vorhandene `TKE.Modules.Camera` verwendet sie nicht. Daher bleibt die aktuelle
Ownership beim Game; eine spätere Überführung in `CameraSettings` ist als
`UNKNOWN`/Migrationskandidat dokumentiert, aber nicht vorweggenommen.

## Nicht migriert

Bewusst unverändert bleiben:

- `RuntimeSettingsState`
- `RuntimeSettingsSnapshot`
- `RuntimeSettingsDiffCalculator`
- `SettingsReloadCoordinator`
- `SettingsReloadPolicyResolver`
- `RuntimeSettingsApplyRouter`
- `SettingsWriter`
- `SettingsWriteOriginTracker`
- `EngineSettingsMapper`
- `EngineSettingsValidator`
- `ConfigurationDataAdapter`
- `Engine.toml`-/`Game.toml`-Pfade

Diese Typen referenzieren weiterhin die alten Legacy-Optionen. Ihre Migration
erfordert eine separate Runtime-/Mapping-/Persistence-Phase.

## Vorläufige Migrationseinstufung

| Typ | Richtung | Begründung |
|---|---|---|
| `Internal.Window.Config.WindowConfig` | KEEP vorläufig / ADAPTER später | wird von Infrastructure und Root gemeinsam verwendet |
| `Internal.Input.Backend.Config.InputConfig` | KEEP vorläufig / ADAPTER später | Backend-/Startup-Vertrag über Layergrenze |
| `Internal.Graphics.Config.GraphicsConfig` | KEEP vorläufig / ADAPTER später | wird auch von `TKE.Graphics` verwendet |
| neue `Window.Options.WindowConfig` | KEEP | fachlicher Window-Config-Vertrag |
| neue `Window.Options.WindowSettings` | KEEP | fachlicher Window-Settings-Vertrag |
| neue `Input.Options.InputConfig` | KEEP | fachlicher Input-Config-Vertrag |
| `Internal.Input.Backend.Settings.InputSettings` | KEEP vorläufig | Backend-Polymorphie, nicht fachliche Runtime-Settings |
| neue `Graphics.Options.GraphicsConfig` | KEEP | fachliche Backend-/Composition-Konfiguration |
| neue `Graphics.Options.GraphicsSettings` | KEEP | fachliches VSync-Settings-Modell |
| `API.Module.Window.WindowConfig` | UNKNOWN / REPLACE später | öffentlicher älterer Composition-Vertrag |
| `CyASettings.Camera` | KEEP vorläufig / UNKNOWN | aktuelle Verwendung ist Game-owned |

## Deferred

Spätere Phasen müssen entscheiden und gegebenenfalls umsetzen:

- Adapter zwischen Modul-Options und technischen Backend-Verträgen
- Aufteilung des alten kombinierten Window-Config-Modells
- Umstellung von `MappedEngineSettings` auf modulare Options
- Umstellung des Runtime-State- und Diff-Modells
- Integration der neuen Options in `ConfigManager`
- öffentliche Zugriffsverträge über `IConfig`
- Camera-owned Settings
- Persistence und Dateiformat-Zuordnung
- Runtime Reload, Apply und Recreate
- fachliche Validation
