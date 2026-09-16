# Phase 8 - Settings

Status: Engine- und Game-Settings getrennt von Config eingefuehrt.

## Grundsaetzliche Trennung

```text
Config
  -> unveraenderbarer Aufbau / Backend-Auswahl

Settings
  -> gewuenschte, veraenderbare Systemeigenschaften

Runtime State
  -> tatsaechlicher aktueller Systemzustand
```

## Engine Config

`Config/Engine.toml` enthaelt nur Aufbau- und Auswahlwerte:

```toml
[Window]
Backend = "SilkNet"

[Graphics]
Backend = "Vulkan"

[Input]
Backend = "SilkNet"
EnableKeyboard = true
EnableMouse = true
EnableGamepad = false

[Cursor]
Backend = "SilkNet"
```

Backend-Auswahl und Input-Geraeteerzeugung verbleiben Config, weil sie die
Zusammensetzung beziehungsweise Aktivierung der Infrastruktur bestimmen.

## Engine Settings

`Config/Settings/Engine.toml` ist jetzt die Quelle fuer laufende Eigenschaften:

```toml
[Window]
Title = "TKing Engine"
Width = 1280
Height = 720
Fullscreen = false
Borderless = false

[Graphics]
VSync = true
```

Das Window-Modul besitzt jetzt neben dem Backend-Config-Contract ein eigenes
mutables `WindowSettings`-Objekt. Die Werte werden aus der Settings-Quelle in
`WindowModule.Config()` uebernommen und fuer die initiale Wire-Komposition
verwendet. Sie sind nicht Teil des Window-Backend-Configs.

`VSync` wird aus Engine Settings in Graphics- und Window-Presentation-Daten
uebernommen. Ob der konkrete Backend-Wechsel waehrend Runtime ohne Neuaufbau
moeglich ist, bleibt backendabhaengig und ist noch kein Hot-Reload-/Persistence-
Feature.

## Game Settings

`Config/Settings/Game.toml` wird als eigene Game-Quelle geladen:

```toml
[camera]
invert_x = false
invert_y = false
sensitivity = 0.0025
```

TKE interpretiert diese Werte nicht. CyA implementiert
`IGameSettingsConsumer` und erzeugt daraus eigene mutable Settings:

- `CyASettings`
- `CameraSettings`

Die Camera-Settings bleiben im Game. Sie wurden nicht nach `TKE.API`,

## Datenfluss

```text
Settings/Engine.toml
    -> TKE Configuration Infrastructure
    -> Composition
    -> Internal ConfigurationData
    -> WindowModule.Config / GraphicsModule.Config

Settings/Game.toml
    -> TKE Configuration Infrastructure
    -> Composition
    -> IGameSettingsConsumer
    -> CyASettings / CameraSettings
```

Weder WindowModule noch CyAGame laden Dateien selbst.

## Runtime State

Runtime State bleibt getrennt:

- aktuelle Client-/Framebuffer-Extents
- tatsächliche Resize-Zustaende
- Focus-/Window-Lifecycle-Zustand
- MousePosition und MouseDelta
- aktuelle Cursor-Modi
- Frame-, Graphics- und Swapchain-Zustaende

Diese Werte werden nicht in `WindowSettings` oder Game Settings gespeichert.

## Backend-Settings-Namen

Die bisherigen abstrakten `*Settings`-Typen fuer Backend-Auswahl waren
semantisch Config. Der Window-Contract wurde deshalb als
`WindowBackendConfig` eingeordnet. Das konkrete mutable Window-Objekt heisst
`WindowSettings`.

Graphics-, Input- und Cursor-Backend-Contracts bleiben technische interne
Backend-Config-Vertraege; sie sind nicht Runtime Settings.

## Ownership und Visibility

- Window Settings gehoeren dem Window-System.
- Graphics Settings gehoeren dem Graphics-System.
- Game Settings gehoeren CyA beziehungsweise dem jeweiligen Game.
- TOML bleibt technische Quelle hinter Infrastructure.
- technische Loader-, Parser-, Source- und Model-Typen bleiben intern.
- keine zentrale `EngineSettings`-, `SettingsManager`- oder `GlobalSettings`-Klasse
  wurde eingefuehrt.

## Nicht enthalten

- Settings Persistence
- automatisches Schreiben geaenderter Settings
- Hot Reload
- File Watcher
- globale Settings-Events
- Runtime Window-Mode-Switching
- Mod Settings

## Verifikation

- Engine Settings und Game Settings sind getrennte Quellen.
- Runtime-Settings-Werte liegen nicht mehr in `Engine.toml`.
- Engine Config enthaelt weiterhin Backend-/Aufbauwerte.
- TKE kennt keine Game-spezifischen Settings-Bedeutungen.
- `dotnet build The-King-Engine.sln --no-restore`: erfolgreich.
- `dotnet test The-King-Engine.sln --no-build`: erfolgreich ohne Testfehler.
