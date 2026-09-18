# Phase 11 Nachtrag 3 - Hot Reload und echtes Borderless

## Hot Reload

Engine Settings werden über die bestehende Reload-Pipeline bis zum laufenden
Window angewendet:

```text
Settings/Engine.toml
    -> FileSystemWatcher
    -> Runtime PreTick
    -> Parse / Validate / Diff
    -> WindowModule.ReloadSettings
    -> IWindowSettingsApplier
    -> SilkNetWindowDevice
```

Das Settings-Objekt wird nicht nur aktualisiert; der aktive Backend-Zustand wird
tatsächlich über die vorhandene Apply-Grenze geändert. F11 und Hot Reload
verwenden denselben Backend-Pfad.

## Borderless

Borderless verwendet die vollständigen Bounds des relevanten Monitors, nicht die
Work Area. Das Backend setzt:

- Rahmen-Styles auf borderless
- Display-Bounds-Größe
- tatsächlichen Monitor-Ursprung
- normale Window-Z-Order über die Silk.NET-Window-API plus die begrenzte
  Windows-Backend-Operation `SetWindowPos(HWND_TOP, ...)`

`HWND_TOPMOST`, `TopMost` und eine eigene native Fullscreen-Schicht werden nicht
verwendet. `SetWindowLongPtr` wird ausschließlich zum Entfernen und
Wiederherstellen der notwendigen Window Styles verwendet. Fullscreen bleibt der
separate Silk.NET-State.

Fullscreen bleibt der separate native Fullscreen-State und behält die
Displaygrößensteuerung bei Silk.NET.

## Windowed Runtime State

Vor dem Verlassen von Windowed speichert das Backend die tatsächliche Position
und Größe. Beim Rückwechsel werden diese Werte restauriert. Borderless- und
Fullscreen-Geometrie überschreibt den Windowed-State nicht und wird nicht
persistiert.

## Mouse Delta

Nach einer Mode-Transition setzt der bestehende Input-PreUpdate-Guard über
`IMouseDeltaControl` den akkumulierten Mouse Delta zurück. Die Camera kennt
weder Window Modes noch die Ursache des Resets.

## Grenzen

- keine neue Display-/Monitor-Abstraktion
- keine direkte Window-/Camera-Abhängigkeit
- keine automatische Persistenz des Runtime Windowed State
- keine neue ProjectReference oder PackageReference
