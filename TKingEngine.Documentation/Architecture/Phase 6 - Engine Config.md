# Phase 6 - Engine Config

Status: Zentrale `EngineConfig` entfernt und Engine-Config auf Besitzer verteilt.

## Migrationsergebnis

Die bisherige `TKingEngine.Root/Engine/Config/EngineConfig.cs` wurde entfernt.
Es gibt keine zentrale Ersatzklasse wie `EngineConfiguration`,
`EngineOptions` oder `EngineRuntimeConfig`.

Die Composition erzeugt nur noch die konkreten Inputs, die ein Modul fuer den
aktuellen Aufbau benoetigt. Diese lokalen Werte sind keine globale Config-
Sammlung und werden nicht als gemeinsamer Configuration-Store verwaltet.

## Alte Werte

| Alter Wert | Besitzer | Einordnung | Umsetzung |
| --- | --- | --- | --- |
| `GraphicsSettings` | Graphics | Engine Config; Backend-Auswahl | `GameCompositionBuilder` waehlt aktuell Vulkan; `Graphics.Backend` wird validiert |
| Vulkan-Settings | Graphics | Engine Config; API-Aufbau | Vulkan-Settings werden direkt fuer Graphics/Window-Komposition erzeugt |
| `GraphicsConfig.VSync` | Graphics Presentation | initialer Setup-Wert; spaeter Settings-Kandidat | `GraphicsModule.Config()` und Window-Config-Verwendung uebernehmen `Graphics.VSync` |
| `WindowSettings` | Window | Engine Config; Backend-Auswahl | WindowModule erhaelt SilkNet-Backend; `Window.Backend` wird validiert |
| `WindowConfig.Title` | Window | initialer Setup-Wert; spaeter Settings-Kandidat | WindowModule uebernimmt `Window.Title` in `Config()` |
| `WindowConfig.Width` | Window | initiale angeforderte Ausdehnung; spaeter Settings-Kandidat | WindowModule uebernimmt `Window.Width` in `Config()` |
| `WindowConfig.Height` | Window | initiale angeforderte Ausdehnung; spaeter Settings-Kandidat | WindowModule uebernimmt `Window.Height` in `Config()` |
| `WindowConfig.Resizable` | Window | Aufbau-/Fenstereigenschaft | WindowModule uebernimmt Wert in `Config()` |
| `WindowConfig.Fullscreen` | Window | initialer Modus; spaeter Settings-Kandidat | WindowModule uebernimmt Wert in `Config()` |
| `WindowConfig.Borderless` | Window | initialer Modus; spaeter Settings-Kandidat | WindowModule uebernimmt Wert in `Config()` |
| `CursorSettings` | Cursor | Engine Config; Backend-Auswahl | CursorModule erhaelt SilkNet-Backend; `Cursor.Backend` wird validiert |
| `InputSettings` | Input | Engine Config; Backend-Auswahl | InputModule erhaelt SilkNet-Backend; `Input.Backend` wird validiert |
| `InputConfig.EnableKeyboard` | Input | Engine Config; Geraeteerzeugung | InputModule uebernimmt Wert in `Config()` |
| `InputConfig.EnableMouse` | Input | Engine Config; Geraeteerzeugung | InputModule uebernimmt Wert in `Config()` |
| `InputConfig.EnableGamepad` | Input | Engine Config; Geraeteerzeugung | InputModule uebernimmt Wert in `Config()` |

Nicht vorhanden und daher nicht erfunden:

- Renderer Config
- EngineLoop Config
- Timing Config
- Audio Config
- Physics Config
- Asset-, Shader- oder Mesh-Config

## Runtime State und Settings

Die folgenden Werte wurden nicht in Engine Config aufgenommen:

- aktuelle Window- und Framebuffer-Extents
- aktuelle Maus-/Input-Zustaende
- aktueller Cursor-Zustand
- aktuelle Graphics-/Swapchain-Extents
- Frame- und Loop-Zustand

Diese verbleiben in den bestehenden State-, Context-, Facade- und Manager-
Strukturen.

Window-Titel, Groesse, Fullscreen, Borderless und VSync werden in dieser Phase
als initiale Setup-Werte aus `Engine.toml` uebernommen, weil das bestehende
Backend sie beim Aufbau benoetigt. Ob und wie sie zur Laufzeit veraendert
werden, bleibt ausdruecklich eine spaetere Settings-Entscheidung.

## Engine.toml

CyA verwendet jetzt folgende Struktur:

```toml
[Window]
Backend = "SilkNet"
Title = "TKing Engine"
Width = 1280
Height = 720
Resizable = true
Fullscreen = false
Borderless = false

[Graphics]
Backend = "Vulkan"
VSync = true

[Input]
Backend = "SilkNet"
EnableKeyboard = true
EnableMouse = true
EnableGamepad = false

[Cursor]
Backend = "SilkNet"
```

Die Datei wird weiterhin durch die Composition-Source-Registrierung geladen.
Kein Modul liest die Datei selbst und kein Modul kennt TOML.

## Lifecycle

```text
Engine.toml
    -> ConfigurationSourceRegistry
    -> ConfigLoader / TOML-Infrastructure
    -> ConfigurationDataAdapter
    -> TKE.Internal.ConfigurationData
    -> Module.Config()
    -> Wire()
    -> Validate()
    -> Activate()
```

In `GameCompositionBuilder` werden nur die jeweiligen Modul-Inputs erzeugt.
Die Module übernehmen Werte aus ihrer eigenen Section in `Config()`:

- Window: `WindowModule.Config()`
- Graphics: `GraphicsModule.Config()`
- Input: `InputModule.Config()`
- Cursor: Backend-Auswahl wird in Composition validiert; es existieren keine
  weiteren Cursor-Config-Werte

Der Renderer besitzt aktuell keine Config und wurde nicht künstlich erweitert.

## Sichtbarkeit

Die technischen Daten gelangen über `TKE.Internal.ConfigurationData` zu den
Modulen. Es gibt keine direkte Module-Abhängigkeit auf
`TKE.Infrastructure.Configuration`.

Die fachlichen Config-Typen `WindowConfig`, `GraphicsConfig` und `InputConfig`
bleiben bestehende interne Engine-Verträge innerhalb der aktuellen Assembly-
Grenzen. Eine vollständige Sichtbarkeitsbereinigung ihrer öffentlichen
Backend-Signaturen ist ein separater API-/Assembly-Schritt und wurde nicht als
verdeckte Phase-6-Kompatibilitätsänderung durchgeführt.

## Entfernte zentrale Struktur

Entfernt:

- `TKingEngine.Root/Engine/Config/EngineConfig.cs`

Migrierte Consumer:

- `EngineBootstrap`
- `TKingEngine`
- `GameCompositionBuilder`
- Window-, Graphics-, Input- und Cursor-Modulregistrierung

Es existieren keine Code-Referenzen mehr auf den Typ `EngineConfig`.

## Phase 8 offen

- Runtime-Änderung von Window Width/Height/Fullscreen/Borderless
- Runtime-Änderung von VSync, sofern Backend-fähig
- Settings-Persistence
- Hot Reload und File Watcher
- fachliche Settings-Verträge pro Besitzer

## Phase 7 offen

- Game-eigene `Game.toml`-Sections
- Game-spezifisches Binding und Defaults
- Bereitstellung der Game Config ohne Engine-Fachinterpretation
- Game- und Engine-Config-Validierungsgrenzen
