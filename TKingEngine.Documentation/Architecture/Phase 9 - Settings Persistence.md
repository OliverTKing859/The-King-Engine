# Phase 9 - Settings Persistence

Status: Explizites Speichern von Engine- und Game-Settings umgesetzt.

## Save-Grenze

```text
Runtime Settings
    -> Besitzer liefert formatneutrale Settings-Daten
    -> Composition ordnet die Daten einer Settings-Quelle zu
    -> TOML Writer
    -> Config/Settings/Engine.toml oder Config/Settings/Game.toml
```

Die Runtime-Settings bleiben Besitzer ihrer Werte. TOML ist nur die
Persistenzdarstellung.

## Explizite API

`TKingEngine` stellt zwei explizite Vorgänge bereit:

- `SaveEngineSettings()`
- `SaveGameSettings()`

Es gibt kein Autosave, keinen Setter-basierten Dateizugriff, keinen Shutdown-
Save, keinen File Watcher und keinen globalen Persistence-Manager.

## Engine Settings

`SaveEngineSettings()` exportiert ausschließlich die Settings von Window und
Graphics:

- Window Title
- Window Width/Height
- Window Resizable
- Window Fullscreen/BorderlessFullscreen
- Graphics VSync

Window-/Graphics-Runtime-State wie tatsächliche Extents, Focus, Framebuffer-
oder Swapchain-Zustand wird nicht gespeichert.

Die technische Ausgabe erfolgt nach:

```text
Config/Settings/Engine.toml
```

## Game Settings

Ein Game kann `IGameSettingsProvider` implementieren. CyA liefert seine eigenen
`CyASettings`-Daten und speichert sie nach:

```text
Config/Settings/Game.toml
```

TKE kennt dabei weder Camera-, World- noch Gameplay-Bedeutungen. Es verwendet
nur die formatneutrale Boundary `IGameConfiguration`.

## Defaults und fehlende Dateien

- fehlende Engine-Settings-Datei: Window-/Graphics-Settings verwenden ihre
  fachlichen Code-Defaults; ein expliziter Save erzeugt die Datei
- fehlende Game-Settings-Datei: CyA verwendet `CyASettings.Defaults`; ein
  expliziter Save erzeugt die Datei
- fehlender einzelner Wert: der jeweilige Besitzer verwendet seinen Default
- fehlende Section: der jeweilige Besitzer verwendet seine Defaults

Defaults werden beim Laden nicht automatisch persistiert.

## Validation

- Window Width und Height muessen vor dem Engine-Save positiv sein.
- CyA Camera Sensitivity muss groesser als null sein.
- ungueltige Settings werden vor dem Schreiben abgelehnt.

Es wurde kein allgemeines Validation-Framework eingefuehrt.

## Atomisches Schreiben

Der TOML-Writer schreibt zuerst eine temporäre Datei und ersetzt die Ziel-Datei
erst nach erfolgreichem Abschluss. Ein fehlgeschlagener Schreibvorgang lässt die
bisherige Settings-Datei möglichst unverändert.

## Architekturgrenzen

- Window und CyA schreiben keine Dateien selbst.
- Game-Code verwendet keine TOML-Typen.
- TOML Writer und Source-Zugriff bleiben in
  `TKE.Infrastructure.Configuration.Formats.Toml` beziehungsweise Sources.
- keine zentrale Settings-Klasse oder Persistence-Instanz wurde eingeführt.
- ProjectReferences und PackageReferences wurden in Phase 9 nicht verändert.

## Nicht enthalten

- automatisches Speichern
- Settings Persistence bei Shutdown
- Hot Reload
- File Watcher
- JSON/JSON5/YAML
- Mod Settings
- globale Settings-Events

## Verifikation

- `dotnet build The-King-Engine.sln --no-restore`: erfolgreich
- `dotnet test The-King-Engine.sln --no-build`: erfolgreich ohne Testfehler
- Engine- und Game-Save verwenden getrennte Settings-Quellen
- Runtime State wird nicht exportiert
