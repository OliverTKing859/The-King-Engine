# Phase 11 Nachtrag 3

Der Settings-Hot-Reload-Apply und das echte Borderless-Verhalten sind jetzt im
laufenden Window-Pfad umgesetzt.

## Hot Reload

Eine Änderung von `Settings/Engine.toml` wird im bestehenden Watcher erkannt,
im Runtime-PreTick geladen, validiert und über `WindowModule.ReloadSettings`
angewendet. Die Änderung endet nicht beim Settings-Objekt, sondern läuft über:

```text
WindowModule
    -> IWindowSettingsApplier
    -> SilkNetWindowDevice
    -> Silk.NET Window API
```

F11 verwendet den gleichen neutralen Window-Apply-Pfad.

## Borderless

Borderless verwendet vollständige Monitor-Bounds, wird auf dem relevanten
Monitor positioniert. Es wird kein `TopMost`-Hack verwendet; die Umsetzung
bleibt vollständig in der Silk.NET-Window-API.

Borderless bleibt ein Window und wird nicht in Fullscreen umbenannt.

## Windowed State

Position und Größe des letzten echten Windowed-Zustands werden nur im Backend-
Runtime-State gehalten. Beim Rückwechsel aus Borderless oder Fullscreen werden
sie restauriert und niemals automatisch persistiert.

## Mouse Delta

Der bestehende `IMouseDeltaControl`-Pfad wird nach einer Mode-Transition im
Input-PreUpdate verwendet. Dadurch erzeugen Repositionierung und Resize keinen
künstlichen Camera-Impuls.
