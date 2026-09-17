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

## Minimale native Ergänzung

Die verbleibende Lücke liegt damit bei der normalen Windows-Z-Order eines
Borderless-GLFW-Windows. Das Backend verwendet beim Borderless-Apply jetzt
genau eine kleine native Ergänzung:

```text
SetWindowPos(HWND_TOP,
             Monitor.Bounds.Origin,
             Monitor.Bounds.Size,
             SWP_FRAMECHANGED | SWP_SHOWWINDOW | SWP_NOACTIVATE)
```

Nicht verwendet werden:

- `HWND_TOPMOST`
- `TopMost`
- `SetWindowLongPtr`
- eigene native Style-Schicht
- native Fullscreen-Simulation

Fullscreen bleibt vollständig Silk.NET/GLFW überlassen.

## Lifecycle

Die native Borderless-Operation läuft nach dem vorhandenen Silk.NET-Apply von
Mode, Position und Größe sowie beim Startup nach dem Window-Load. F11 und Hot
Reload verwenden weiterhin denselben Window-Apply-Pfad.

## Ergebnis

- Windowed bleibt normales Silk.NET-Window.
- Borderless bleibt `Normal + Hidden + Monitor.Bounds`.
- Fullscreen bleibt echter Silk.NET-Fullscreen.
- Windowed Runtime State bleibt erhalten.
- Mouse-Delta-Control bleibt an Mode-Transitions gekoppelt.
- Projektabhängigkeiten wurden nicht verändert.
