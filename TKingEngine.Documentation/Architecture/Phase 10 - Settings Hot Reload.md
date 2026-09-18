# Phase 10 - Settings Hot Reload

Status: Kontrollierter Settings-Reload ueber den bestehenden Runtime-PreUpdate.

## Pipeline

```text
Settings/Engine.toml oder Settings/Game.toml
    -> SettingsFileWatcher
    -> debounced pending signal
    -> Runtime PreTick
    -> ConfigLoader / TOML Parser
    -> neue Settings-Daten
    -> Validation / Diff
    -> zustaendiger Besitzer
    -> Runtime Apply
```

Der FileWatcher laedt und interpretiert keine Dateien. Er setzt nur ein
coalesctes Aenderungssignal. Die eigentliche Reload-Pipeline laeuft im
bestehenden Runtime-PreUpdate und nicht direkt im Watcher-Callback.

## Debouncing und Datei-Lebenszyklus

`SettingsFileWatcher` beobachtet `Changed`, `Created`, `Deleted` und `Renamed`.
Mehrere Events werden in einem kurzen 250-ms-Fenster zusammengefasst.

Der Loader liest erst nach diesem Fenster. Temporäre Dateien und atomisches
Ersetzen werden damit nicht als einzelne unmittelbare Runtime-Anwendung
behandelt. Fehlt eine Datei beim Reload, bleibt der bisherige Runtime-Stand
erhalten. Ein spaeteres `Created`-Event kann den Reload erneut ausloesen.

## Engine Settings

Aktuell live angewendet werden Window Settings:

- Title
- Width
- Height
- Resizable
- Fullscreen
- BorderlessFullscreen

Der Window-Owner erzeugt einen Kandidaten, validiert positive Dimensionen,
vergleicht ihn mit den aktuellen Settings und wendet nur bei einer echten
Aenderung ueber `IWindowSettingsApplier` an das aktive Backend an.

Graphics Backend, Window Backend, Input Backend und Cursor Backend sind Config
und werden nicht per Hot Reload veraendert. VSync wird neu geladen, aber in
dieser Phase nicht live am Graphics-Backend angewendet, weil der bestehende
Backend-Vertrag dafuer keinen sicheren Runtime-Apply-Pfad besitzt.

## Game Settings

Game Settings werden neutral neu geladen und nur an
`IGameSettingsConsumer.ConfigureSettings(...)` weitergereicht. TKE interpretiert
keine Game-Sections oder Keys. CyA entscheidet selbst, wie Camera Settings
angewendet werden.

## Fehlerbehandlung

- fehlende Settings-Datei: aktueller Runtime-Stand bleibt erhalten
- TOML-/Ladefehler: Reload wird verworfen und geloggt
- ungueltige Window-Dimensionen: Reload wird verworfen
- ungueltige CyA-Sensitivity: Game Settings bleiben unveraendert
- teilweise ungueltige neue Settings: atomarer Reload, keine Teilanwendung

Der vorherige gueltige Runtime-Zustand bleibt erhalten.

## Save und Reload

Ein expliziter Save kann ein Watcher-Event erzeugen. Der anschliessende Reload
findet bei unveraenderten Daten keinen Window-Diff. Hot Reload speichert niemals
automatisch zurueck und erzeugt daher keinen Save/Reload-Zyklus.

## Threading

Der Watcher-Callback verändert keine Runtime-Systeme. Er setzt nur ein
thread-sicheres Pending-Flag. Die Anwendung erfolgt im bestehenden Runtime-
PreTick auf dem Runtime-Ausführungspfad. Es wurde keine neue Threading-
Architektur, kein globaler EventBus und kein SettingsManager eingeführt.

## Runtime State

Runtime State wird weder aus der Datei als Settings interpretiert noch zurück
geschrieben. Window Extents, Focus, Input State, Cursor State, Frame State und
Graphics-/Swapchain-State bleiben Runtime State.

## Visibility und Dependencies

- `SettingsFileWatcher` ist ein internes Infrastructure-Element.
- `SettingsReloadCoordinator` ist ein interner Root-/Runtime-Adapter.
- Module kennen keinen FileWatcher und keinen TOML-Typ.
- ProjectReferences und PackageReferences wurden in Phase 10 nicht verändert.

## Bewusst nicht enthalten

- Hot Reload von `Engine.toml` oder `Game.toml`
- automatische Settings-Persistence
- File Watcher für Config
- globaler SettingsManager
- Mod Settings Hot Reload
- JSON/JSON5/YAML
- neue Threading-/Worker-Architektur
