# Borderless Diagnose und Fix

## Ursache

TKE verwendet `Silk.NET 2.23.0` und `Silk.NET.Windowing 2.23.0`. In dieser
Version wird unter Windows zuerst `GlfwPlatform` geladen. Der tatsächliche
GLFW-Source zeigt:

- `WindowBorder.Hidden` setzt `Decorated = false` und `Resizable = false`.
- `WindowState.Normal` ruft `glfwRestoreWindow` auf.
- `WindowState.Fullscreen` verwendet `glfwSetWindowMonitor`.
- Position und Größe verwenden `glfwSetWindowPos` und `glfwSetWindowSize`.

`Hidden + Normal` ist damit ein normales dekorationsloses GLFW-Window. Die
Geometrie allein stellt keine besondere Windows-Taskleisten-Z-Order her.

## TKE-Geometrie

Der TKE-Pfad verwendet:

```text
Position = Monitor.Bounds.Origin
Size = Monitor.Bounds.Size
```

Es wird weder `WorkArea` noch ein künstlicher Offset verwendet. Silk.NET 2.23.0
stellt in `IViewProperties` keine separate `GetFullSize()`-API bereit.

## Aktueller Implementierungsstand

Der aktuelle TKE-Code verwendet beim Borderless-Apply den internen
`IWindowPlatform`-Vertrag. Auf Windows delegiert dieser an
`WindowsWindowPlatform`, das Silk.NET und die notwendige Win32-Operation
kombiniert:

```text
WindowState = Normal
WindowBorder = Hidden
Position = Monitor.Bounds.Origin
Size = Monitor.Bounds.Size

GWL_STYLE = GWL_STYLE & ~(WS_CAPTION | WS_THICKFRAME)
SetWindowPos(HWND_TOP, ..., SWP_FRAMECHANGED | SWP_NOACTIVATE | SWP_SHOWWINDOW)
```

`SetWindowLongPtr` sichert und verändert ausschließlich den normalen Window
Style. Der Extended Style wird pro Window gesichert und unverändert
wiederhergestellt. Nicht verwendet werden:

- `HWND_TOPMOST`
- `TopMost`
- eigene native Style-Schicht
- native Fullscreen-Simulation

Fullscreen bleibt vollständig Silk.NET/GLFW überlassen.

## Lifecycle

Die Borderless-Operation läuft über den internen Window-Plattformvertrag. Der
Windows-Adapter wird beim Startup nach dem Window-Load und bei Runtime-
Modewechseln verwendet. F11 und Hot Reload verwenden weiterhin denselben
Window-Apply-Pfad.

## Ergebnis

- Windowed bleibt normales Silk.NET-Window.
- Borderless bleibt `Normal + Hidden + Monitor.Bounds`.
- Fullscreen bleibt echter Silk.NET-Fullscreen.
- Windowed Runtime State bleibt erhalten.
- Mouse-Delta-Control bleibt an Mode-Transitions gekoppelt.
- Projektabhängigkeiten wurden nicht verändert.
