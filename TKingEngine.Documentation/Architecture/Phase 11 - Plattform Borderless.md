# Phase 11 - Plattformübergreifendes Borderless

## Architektur

```text
TKE WindowMode
    -> SilkNetWindowDevice
        -> Silk.NET Window API
```

`SilkNetWindowDevice` verwendet keine eigene Borderless-Platform-Extension.
Die drei Modi werden direkt über Silk.NET abgebildet.

## Plattformen

Windows, Linux und macOS verwenden den gleichen neutralen TKE-Pfad:

```text
Windowed   -> WindowState.Normal + WindowBorder.Resizable/Fixed
Borderless -> WindowState.Maximized + WindowBorder.Hidden
Fullscreen -> WindowState.Fullscreen
```

Es gibt keine künstlichen Linux-/macOS-Manager und keine Windows-spezifische
Logik in der TKE-Window-API.

## Borderless

Borderless ist kein Fullscreen und wird nicht durch native P/Invoke- oder
TopMost-Logik ergänzt. Silk.NET verwaltet die Plattformsemantik.

## Runtime State und Input

Der letzte Windowed Runtime State bleibt unabhängig von der Plattform erhalten.
`IMouseDeltaControl` wird nach Mode-Transitions im Input-PreUpdate verwendet.
F11 und Hot Reload nutzen denselben Window-Apply-Pfad.

## Dependencies

Keine `.csproj`-, ProjectReference- oder PackageReference-Einträge wurden
verändert. Silk.NET bleibt auf `2.23.0`.

## Verifikation

- `dotnet build TKingEngine.Root/TKingEngine.Root.csproj --no-restore`: erfolgreich
- `dotnet build CyA/CyA.csproj --no-restore`: erfolgreich
- `dotnet test The-King-Engine.sln --no-build`: erfolgreich ohne Testfehler
