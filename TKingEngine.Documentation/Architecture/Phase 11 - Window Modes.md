# Phase 11 - Window Modes

Status: Neutrale Window Modes, F11 und Hot-Reload-Apply integriert.

## Window Modes

Die neutrale API verwendet:

- `WindowMode.Windowed`
- `WindowMode.BorderlessWindowed`
- `WindowMode.BorderlessFullscreen`
- `WindowMode.Fullscreen`
- `WindowMode.ExclusiveFullscreen`

`WindowMode` ist ein Window-System-Begriff und kein Silk.NET- oder Graphics-
Typ.

Die Modi besitzen getrennte semantische Pfade:

```text
Windowed
    -> normaler dekorierter Windowed-State

BorderlessWindowed
    -> Normal + Hidden + gespeicherte Windowed-Geometrie

BorderlessFullscreen
    -> Normal + Hidden + Monitor.Bounds
       plus plattformspezifische BorderlessFullscreen-Operation

Fullscreen
    -> Silk.NET/GLFW WindowState.Fullscreen

ExclusiveFullscreen
    -> eigener API-Modus; im aktuellen Backend nicht unterstützt
```

BorderlessFullscreen ruft nicht den Fullscreen-Modus auf. Fullscreen ruft nicht
BorderlessFullscreen auf. Beim Eintritt in Fullscreen sichern die Windows- und X11-
Plattformadapter ihren vorhandenen nativen Windowed-Style, sofern noch kein
solcher State für das konkrete Window existiert. Dadurch kann auch
`Fullscreen -> BorderlessFullscreen -> Windowed` den ursprünglichen Windowed-State
wiederherstellen, ohne Fullscreen und BorderlessFullscreen technisch gleichzusetzen.

`ExclusiveFullscreen` wird nicht als normales Fullscreen ausgegeben oder
emuliert. Das aktuelle Silk.NET-/GLFW-Backend besitzt im TKE keine separate
Exclusive-Video-Mode-Implementierung.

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
    -> IWindowPlatform
    -> SilkNetWindowPlatform
    -> Silk.NET Window API
```

`IWindowPlatform` liegt als internes Window-Contract in
`TKingEngine.Internal.Window.Platform`. Der Contract wird pro konkretem
Window instanziiert und enthält nur die benötigten Operationen: Modus anwenden,
Windowed-State erfassen, BorderlessFullscreen-Bounds aktualisieren, Centern sowie Zugriff
auf den bestehenden `INativeWindowHandle`.

Die Silk.NET-Implementierung liegt in der Infrastructure-Schicht. Es gibt keine
globale Plattforminstanz und keine zweite Native-Handle-Abstraktion.

Für Linux ist die Plattformgrenze weiter aufgeteilt:

```text
LinuxWindowPlatform
    ├─ LinuxX11WindowPlatform
    └─ LinuxWaylandWindowPlatform
```

`LinuxX11WindowPlatform` verwendet pro Window den vorhandenen X11-Display- und
Window-Handle, `_MOTIF_WM_HINTS` für Dekorationen sowie X11-Move/Resize-
Anforderungen für die Monitor-Bounds. EWMH-Fullscreen-, Above- oder
Stays-on-top-Properties werden nicht gesetzt.

`LinuxWaylandWindowPlatform` verwendet keine X11- oder XWayland-Operationen.
Normale Windowed-, BorderlessWindowed- und Fullscreen-Anforderungen bleiben bei
GLFW/Silk.NET. Der vollständige TKE-BorderlessFullscreen-Vertrag wird abgelehnt, weil ein
Wayland-Client globale Position und Monitor-Bounds nicht zuverlässig erzwingen
kann.

## Per-Window-Regel

BorderlessFullscreen ist immer eine Operation auf einer konkreten Window-Instanz:

```text
Window A -> eigener Silk.NET-Kontext -> eigener Native Handle -> Platform A
Window B -> eigener Silk.NET-Kontext -> eigener Native Handle -> Platform B
```

`WindowRegistry` hält die Instanzen und `WindowInstance` hält jeweils Window,
Context und Ressourcen zusammen. Der Windowed-/native Restore-State liegt in
der jeweiligen Plattforminstanz. Es gibt keinen globalen BorderlessFullscreen-State,
kein statisches HWND und keine statische X11- oder Wayland-Window-ID.

`WindowModule.WindowId` bezeichnet weiterhin das einzelne Window des aktuellen
Legacy-Bootstrap-/Runtime-Pfades für Graphics, Input und Cursor. Diese Auswahl
ist keine globale Identität der Plattformimplementierung; zusätzliche
Registry-Instanzen besitzen unabhängige Plattformobjekte und Zustände.

## BorderlessFullscreen Monitorwechsel

Der BorderlessFullscreen-Monitor wird pro Plattforminstanz aus dem aktuellen
`window.Monitor` gelesen. Die Plattform speichert nur den zuletzt angewendeten
Monitor-Schlüssel aus `Monitor.Bounds.Origin` und `Monitor.Bounds.Size` sowie
die aktuell angewendete Geometrie. Bei einem bestehenden Resize-Callback wird
damit erkannt, ob sich Monitor oder Bounds tatsächlich geändert haben.

Nur dann wird die native Bounds-Operation erneut angefordert. Es gibt keinen
globalen Monitor-Poller und keinen globalen `CurrentMonitor`-Zustand.

Der gespeicherte `WindowedWindowState` wird bei diesem Wechsel nicht verändert:

```text
Windowed(A)
    -> BorderlessFullscreen(A)
    -> BorderlessFullscreen(B)
    -> Windowed
    -> Windowed(A)
```

`Monitor.Bounds` wird verwendet, nicht `WorkArea`. Monitor-Entfernung und
DPI-/Content-Scale-Konvertierung besitzen weiterhin keine plattformübergreifend
garantierte TKE-Abstraktion. Wenn die Plattform keinen aktuellen Monitor mehr
    liefert, kann der BorderlessFullscreen-Refresh nicht sicher fortgesetzt werden und meldet
dies über den bestehenden Plattformfehlerpfad.

## Resize, Framebuffer und Graphics

BorderlessFullscreen erzeugt keinen eigenen Resize- oder DPI-Pfad. Die bestehende Kette
bleibt maßgeblich:

```text
Silk.NET Resize
    -> SilkNetWindowDevice
    -> IWindow.OnResize
    -> EngineLoop / WindowResizedEvent
    -> GraphicsModule
    -> GraphicsManager.Resize
    -> GraphicsPresenter.Resize
    -> VulkanSwapchainManager.OnSwapchainInvalidated
```

`SilkNetWindowDevice` speichert aktuell `ClientExtent` und `FramebufferExtent`
aus demselben Backend-Resizewert. Das ist die bestehende DPI-Lücke, nicht eine
BorderlessFullscreen-Sonderregel. Die zentralen Render-Consumer verwenden dennoch den
vorhandenen `FramebufferExtent`: `EngineLoop` baut daraus den `FrameContext`,
und `GraphicsModule` verwendet ihn für die Graphics-Extent. Ein Resize auf
`0 × 0` wird vom Vulkan-Swapchainpfad als Minimierung behandelt und nicht als
gültige Swapchain-Größe rekonstruiert.

Es gibt weiterhin keine TKE-DPI-/Content-Scale-Notification und keine zweite
Resize- oder Swapchain-Logik für BorderlessFullscreen.

## Graphics-Grenze

Die BorderlessFullscreen- und Plattformimplementierungen referenzieren keine Graphics-,
Renderer- oder Swapchain-Typen. Sie führen ausschließlich Window-Operationen
aus und lassen native Größenänderungen über `IWindow.OnResize` in den bereits
bestehenden Lifecycle laufen.

Die allgemeine Infrastructure-Schicht besitzt weiterhin eine bestehende
Kopplung zu `TKingEngine.Graphics`, weil `SilkNetWindowDevice` beim Erstellen
des Silk.NET-Windows die vorhandenen `GraphicsSettings` in eine
Silk.NET-Context-API übersetzt. Diese Kopplung gehört zur bestehenden
Window-/Context-Erstellung und wird von BorderlessFullscreen nicht verwendet, um
Graphics zu resizen, Renderer zu steuern oder eine Swapchain zu recreaten.

    Der tatsächliche Resize-Datenfluss bleibt außerhalb der BorderlessFullscreen-Plattform:

```text
Window Platform
    -> IWindow.OnResize
    -> EngineLoop / GraphicsModule
    -> GraphicsManager
    -> GraphicsPresenter / Swapchain
```

Es gibt keinen BorderlessFullscreen-spezifischen Graphics-Callback und keine direkte
Window-zu-Swapchain-Abhängigkeit.

## Plattformauswahl

Die Window-Plattform wird zentral in der Infrastructure-Fabrik ausgewählt:

```text
SilkNetWindowDevice
    -> WindowPlatformFactory
    -> WindowsWindowPlatform
    -> LinuxWindowPlatform
    -> SilkNetWindowPlatform (bestehender neutraler Silk.NET-Pfad)
```

Unter Linux erfolgt die Backend-Auswahl nicht allein anhand des Betriebssystems.
`LinuxWindowPlatform` liest nach der nativen Window-Initialisierung den
vorhandenen `INativeWindowHandle` und wählt einmalig pro Window:

```text
X11-Display + X11-Window
    -> LinuxX11WindowPlatform

Wayland-Display + Wayland-Surface
    -> LinuxWaylandWindowPlatform
```

Damit werden OS-Erkennung und konkretes Windowing-Backend getrennt behandelt.
Es gibt keine verstreuten OS-Abfragen im Window-Manager und keine X11-Annahme
für Wayland.

Die `RuntimeInformation`-Prüfung in der Vulkan-Surface gehört ausschließlich zur
Graphics-Surface-Erstellung und ist keine Window- oder BorderlessFullscreen-Plattformwahl.
Eine separate Cocoa-Plattformimplementierung ist im aktuellen Repository nicht
vorhanden; macOS fällt deshalb auf den bestehenden Silk.NET-Windowing-Pfad
zurück und erhält keine nicht vorhandene native Cocoa-Garantie.

Die aktuelle Silk.NET-Umsetzung setzt:

- Windowed: normaler Window-State und sichtbarer Rahmen
- BorderlessWindowed: normaler Window-State und `WindowBorder.Hidden`
- BorderlessFullscreen: normaler Window-State, `WindowBorder.Hidden` und `Monitor.Bounds`
- Fullscreen: Silk.NET Fullscreen-State
- ExclusiveFullscreen: derzeit nicht unterstützt; der Modus wird nicht als
  normales Fullscreen aliasiert

BorderlessWindowed, BorderlessFullscreen und Fullscreen bleiben semantisch getrennt.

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
    Windowed -> Fullscreen -> BorderlessFullscreen -> Windowed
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
- Monitor-/Display-Management bleibt beim Window-Backend
- Native OS-Manipulationen für BorderlessFullscreen liegen in den konkreten Plattformimplementierungen
- Settings Save und Hot Reload bleiben getrennte explizite Vorgänge

## Nicht enthalten

- neue Monitor-/Display-Architektur
- Vulkan-/OpenGL-Abhängigkeiten in neutralen Window-Typen
- globale WindowManager-/WindowService-Instanz
- neue Lifecycle-Phase
- neue ProjectReferences oder PackageReferences
