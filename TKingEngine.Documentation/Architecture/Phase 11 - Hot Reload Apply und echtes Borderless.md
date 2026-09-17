# Phase 11 Nachtrag 3 - Hot Reload Apply und echtes Borderless

## Hot Reload Apply

Der Settings-Reload verwendet weiterhin den vollständigen Window-Apply-Pfad:

```text
Settings/Engine.toml
    -> FileSystemWatcher
    -> Runtime PreTick
    -> Parse / Validate / Diff
    -> WindowModule.ReloadSettings
    -> IWindowSettingsApplier
    -> SilkNetWindowDevice
```

Ein geänderter Mode bleibt damit nicht nur im Settings-Objekt, sondern erreicht
das laufende Backend tatsächlich.

## Gemeinsamer Pfad

F11 verwendet `IWindow.SetMode(...)`. Hot Reload verwendet
`WindowModule.ReloadSettings(...)`; beide enden im Backend-Apply und verwenden
dieselbe Mode-/Size-/Position-Logik.

Explizites Speichern bleibt davon getrennt und wird nicht automatisch durch
Hot Reload ausgelöst.

## Borderless Windowed

Borderless verwendet die vollständigen Monitor-Bounds des aktuellen Monitors.
Die bestehende Silk.NET-Monitorinformation wird wiederverwendet; es wurde keine
neue Display-Abstraktion eingeführt.

Nach dem Setzen der Größe wird das Window über die bestehende `Center()`-Logik
auf dem relevanten Monitor positioniert. Die Monitorposition wird dabei in die
Berechnung einbezogen; `(0, 0)` wird nicht hart codiert.

Borderless bleibt ein normales Window mit verstecktem Rahmen. Fullscreen bleibt
der separate Silk.NET-Fullscreen-State.

Das Backend verwendet ausschließlich die Silk.NET-Window-API. Es setzt den
normalen Window-State, `WindowBorder.Hidden`, Monitor-Origin und Monitor-Größe.
Es gibt keinen `TopMost`-Hack und keine eigene Win32-Frame- oder Z-Order-
Implementierung.

## Windowed State

Vor dem Verlassen von Windowed speichert das Backend temporär:

- letzte echte Windowed-Position
- letzte echte Windowed-Größe

Beim Rückwechsel von Borderless oder Fullscreen werden diese Werte restauriert.
Sie sind Runtime State, werden nicht persistiert und überleben keinen Neustart.

## Mouse Delta

Nach einer tatsächlichen Mode-Transition wird `IMouseDeltaControl` im Input-
PreUpdate verwendet. Dadurch wird künstliche Mausbewegung aus Positionierung,
Resize oder Mode-Wechsel vor dem Camera-Update verworfen.

Der Delta wird nicht pauschal pro Frame zurückgesetzt. Camera kennt den Grund
der Transition nicht.

## Grenzen

- keine globale Window-/Camera-Service-Architektur
- kein neuer EventBus
- keine automatische Persistenz des Windowed Runtime State
- keine ProjectReference- oder PackageReference-Änderung
