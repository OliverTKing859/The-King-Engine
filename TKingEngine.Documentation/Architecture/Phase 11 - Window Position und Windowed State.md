# Phase 11 Nachtrag 2 - Window Position und Windowed State

## BorderlessFullscreen Position

Das Silk.NET-Backend verwendet weiterhin die vorhandene Monitorinformation:

```text
window.Monitor.Bounds.Size
```

Beim Wechsel zu `BorderlessFullscreen` wird jetzt in dieser Reihenfolge
gearbeitet:

```text
Mode anwenden
    -> Monitor.Bounds lesen
    -> Window Position auf Monitor.Bounds.Origin setzen
    -> Window Size auf Monitor.Bounds.Size setzen
```

Die Position wird nicht auf `(0, 0)` gesetzt. Sie wird aus den Bounds des aktuell
zugeordneten Monitors und dem vorhandenen Backend-Koordinatensystem abgeleitet.

## Vorheriger Windowed Runtime State

Das Backend merkt sich ausschließlich für die aktuelle Programmlaufzeit:

- `lastWindowedSize`
- `lastWindowedPosition`

Diese Werte werden beim Verlassen eines echten Windowed-Modus aus dem aktuellen
Backend-Zustand gesichert. Sie sind Runtime State und werden nicht nach
`Settings/Engine.toml` geschrieben.

Beim Rückwechsel zu Windowed aus BorderlessFullscreen oder Fullscreen werden sie wieder
angewendet. BorderlessFullscreen-Größe und BorderlessFullscreen-Position überschreiben diesen
Zustand nicht.

Damit funktionieren wiederholte Übergänge:

```text
Windowed A
  -> BorderlessFullscreen
  -> Windowed A
  -> BorderlessFullscreen
  -> Windowed A
```

Ebenso:

```text
Windowed A
  -> BorderlessFullscreen
  -> Fullscreen
   -> BorderlessFullscreen
  -> Windowed A
```

## Mouse Delta

Der bestehende `IMouseDeltaControl`-Mechanismus bleibt unverändert bestehen.
Nach einer Mode-Transition erkennt der Input-PreUpdate den Wechsel und setzt
den akkumulierten Mouse Delta gezielt zurück. Die Camera muss den Grund der
Transition nicht kennen.

F11 und Settings Hot Reload verwenden weiterhin denselben Window-Apply-Pfad.
Der Transition-Guard schützt deshalb beide Wege.

## Grenzen

- Der Windowed Runtime State wird nicht persistiert.
- Es wurde keine neue Monitor-/Display-Abstraktion eingeführt.
- Es wurden keine ProjectReferences, PackageReferences oder `.csproj`-Dateien
  verändert.
- Runtime State und Settings bleiben getrennt.
