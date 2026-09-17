# Phase 11 Nachtrag - Window Mode Bugs und Mouse Delta

## Borderless-Größe

Das Silk.NET-Backend verwendet fuer Borderless Windowed jetzt die bestehende
Monitorinformation:

```text
window.Monitor.Bounds.Size
```

Die drei Modi verhalten sich getrennt:

- Windowed: letzte gueltige Windowed-Größe aus den Settings
- BorderlessWindowed: aktuelle Monitor-Bounds-Größe
- Fullscreen: Backend-Fullscreen-State; die Displaygröße wird vom Backend
  bestimmt

Die letzte Windowed-Größe wird separat behalten und beim Rückwechsel aus
Borderless oder Fullscreen wieder verwendet. Settings werden dabei nicht mit
der Monitorgröße überschrieben.

## Mouse Delta

`IMouseDeltaControl` war bereits im Input-System vorhanden und wird jetzt als
gezielte Transition-Sperre genutzt.

Der Runtime-Ablauf ist:

```text
Window Mode Apply
    -> Backend verändert Window
    -> Input-PreUpdate erkennt Mode-Transition
    -> IMouseDeltaControl.MouseDeltaControl()
    -> Game-/Camera-Update
```

Der Reset löscht nicht pauschal jedes Frame den Mouse Delta. Er wird nur nach
einer erkannten Mode-Änderung ausgelöst. Dadurch erreicht künstliche Maus-
Bewegung aus Resize/Reposition die Camera nicht, normale Mausbewegungen im
folgenden Frame funktionieren aber weiter.

Hot Reload nutzt denselben Window-Apply-Pfad wie F11. Der Input-PreUpdate-
Transition-Guard schützt deshalb beide Wege.

## F11

F11 bleibt eine bestehende Input Action. CyA ruft nur den neutralen
`IWindow.SetMode(...)`-Vertrag auf. Der Backendzugriff bleibt im Window-System.

## Resize und Graphics

Die vorhandene `OnResize`-Kette bleibt unverändert. Borderless-/Fullscreen-
Änderungen führen weiterhin über die bestehende Window-Resize- und Graphics-
Extent-Pipeline.

## Grenzen

- keine neue Display-/Monitor-Abstraktion
- keine direkte Window->Camera-Abhängigkeit
- kein neuer globaler EventBus
- keine Projektabhängigkeitsänderung
- Runtime State wird nicht in Settings umgeschrieben
