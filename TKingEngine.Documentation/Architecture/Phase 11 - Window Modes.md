# Phase 11 - Window Modes

Status: Neutrale Window Modes, F11 und Hot-Reload-Apply integriert.

## Window Modes

Die neutrale API verwendet:

- `WindowMode.Windowed`
- `WindowMode.BorderlessWindowed`
- `WindowMode.Fullscreen`

`WindowMode` ist ein Window-System-Begriff und kein Silk.NET- oder Graphics-
Typ.

## Ebenen

### Window Config

Window Config beschreibt den technischen Aufbau, insbesondere den Window-
Backend-Contract. Backend-Auswahl bleibt in `Config/Engine.toml`.

### Window Settings

`WindowSettings` beschreibt den gewünschten laufenden Zustand:

- Title
- Width
- Height
- Resizable
- Mode

Die Settings liegen in `Config/Settings/Engine.toml`.

### Runtime State

Runtime State bleibt getrennt:

- tatsächliche Client-/Framebuffer-Extents
- Focus
- Minimized-/Resize-State
- tatsächlich angewendeter Backend-Mode
- Window-Lifecycle-State

## Runtime Apply

Hot Reload und Runtime-Aufrufe verwenden die Window-System-Grenze. Das Backend
wird nicht direkt aus dem Watcher angesprochen.

```text
SettingsReloadCoordinator / IWindow.SetMode
    -> WindowModule / WindowFacade
    -> IWindowSettingsApplier
    -> SilkNetWindowDevice
    -> Silk.NET Window API
```

Silk.NET setzt die technische Umsetzung:

- Windowed: normaler Window-State und sichtbarer Rahmen
- BorderlessWindowed: normaler Window-State und `WindowBorder.Hidden`
- Fullscreen: Silk.NET Fullscreen-State

BorderlessWindowed und Fullscreen bleiben semantisch getrennt.

## F11

CyA registriert F11 über das bestehende Input-System als
öffentlichen Window-Vertrag:

```text
F11
    -> Input Action
    -> IWindow.SetMode(...)
    -> WindowFacade
    -> Window Backend
```

Der Toggle-Zyklus ist:

```text
Windowed -> Fullscreen -> BorderlessWindowed -> Windowed
```

## Hot Reload

`SettingsReloadCoordinator` lädt geänderte Engine Settings im Runtime-PreTick.
Die Window Settings werden validiert, verglichen und bei tatsächlicher Änderung
über `IWindowSettingsApplier` angewendet. Ungültige Änderungen werden verworfen.

Graphics Backend, Window Backend, Input Backend und Cursor Backend sind Config
und werden nicht live geändert.

## Resize

Die bestehende Window-Resize-Eventkette bleibt erhalten:

```text
Window Backend
    -> Window OnResize
    -> GraphicsModule
    -> GraphicsManager.Resize
    -> bestehende Graphics-/Renderer-Pipeline
```

Es wurde kein neuer Resize-EventBus eingeführt.

## Fehler und Grenzen

- ungültige Mode-Namen werden beim Settings-Reload verworfen
- Width/Height müssen positiv sein
- ein Backend-Apply-Fehler verändert den bisherigen Settings-Zustand nicht
- Monitor-/Display-Management bleibt beim Silk.NET-Backend
- Settings Save und Hot Reload bleiben getrennte explizite Vorgänge

## Nicht enthalten

- neue Monitor-/Display-Architektur
- Vulkan-/OpenGL-Abhängigkeiten in neutralen Window-Typen
- globale WindowManager-/WindowService-Instanz
- neue Lifecycle-Phase
- neue ProjectReferences oder PackageReferences
