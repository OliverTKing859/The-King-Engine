# Phase 11 Nachtrag 2 - Window Position und Windowed State

## Borderless Position

Das Silk.NET-Backend verwendet weiterhin die vorhandene Monitorinformation:

```text
window.Monitor.Bounds.Size
```

Beim Wechsel zu `BorderlessWindowed` wird jetzt in dieser Reihenfolge
gearbeitet:

```text
Mode anwenden
    -> Monitor Bounds lesen
    -> Window Size auf Monitorgröße setzen
    -> bestehendes Center() verwenden
```

Die Position wird nicht auf `(0, 0)` gesetzt. `Center()` verwendet die Bounds
des aktuell zugeordneten Monitors und das vorhandene Backend-Koordinatensystem.

## Vorheriger Windowed Runtime State

Das Backend merkt sich ausschließlich für die aktuelle Programmlaufzeit:

- `lastWindowedSize`
- `lastWindowedPosition`

Diese Werte werden beim Verlassen eines echten Windowed-Modus aus dem aktuellen
Backend-Zustand gesichert. Sie sind Runtime State und werden nicht nach
`Settings/Engine.toml` geschrieben.

Beim Rückwechsel zu Windowed aus Borderless oder Fullscreen werden sie wieder
angewendet. Borderless-Größe und Borderless-Position überschreiben diesen
Zustand nicht.

Damit funktionieren wiederholte Übergänge:

```text
Windowed A
  -> Borderless
  -> Windowed A
  -> Borderless
  -> Windowed A
```

Ebenso:

```text
Windowed A
  -> Borderless
  -> Fullscreen
  -> Borderless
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
