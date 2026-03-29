# 'Titel / Klasse / System / Subsystem' 'DEUTSCH'

## Zweck

Thread-sicheres Singleton, das die gesamte Eingabeverarbeitung für die Engine koordiniert.
Es initialisiert Eingabegeräte, sammelt rohe Hardwareereignisse in einem gemeinsamen Status und
stellt sowohl direkte Abfragen als auch aktionsbasierte Gameplay-Bindungen für jeden Frame bereit.

---

## Verantwortlichkeiten

•    Initialisierung und Verwaltung von KeyboardDevice, MouseDevice und GamepadDevice über Silk.NETs IInputContext
•    Koordination des Eingabe-Lebenszyklus pro Frame (BeginFrame() / EndFrame()) über alle Geräte und Zustände hinweg
•    Delegierung der Speicherung von Rohzuständen an InputState und von hochrangigen Abfragen an InputAnalyzer
•    Registrierung und Verarbeitung benannter Gameplay-Aktionen über InputRegistry
•    Steuerung der Cursorsichtbarkeit und des Sperrmodus über MouseDevice

---

## Architektur

Hardwaregeräte
→ Device Wrappers
→ InputState
→ InputAnalyzer
→ InputRegistry
→ Game Logic

---

## Pipeline

Engine-Start
WindowManager.Initialize()
→ InputManager.Initialize()

Frame Update
BeginFrame()
→ Device events write to InputState
→ EndFrame(deltaTime)
→ GamepadDevice.Poll()
→ InputRegistry.ProcessActions()
→ InputState.EndFrame()

---

## Abhängigkeiten

•	WindowManager		— stellt den vor der Initialisierung erforderlichen IInputContext bereit
•	InputState			— Rohspeicherung aller Geräteereignisse Frame für Frame
•	InputAnalyzer		— hochrangige Abfrageschicht (halten, drücken, loslassen, Kombinationen, Bewegungsvektoren)
•	InputRegistry		— benannte Aktionszuordnungen mit Ereignisverteilung
•	KeyboardDevice /
	MouseDevice /
    GamepadDevice		– Silk.NET-Geräte-Wrapper
•	Logger				– Diagnoseausgabe bei Initialisierung, Cursoränderungen und Entsorgung

---

## Geplante Implementierungen

•    GetVerticalMovement() wird auf InputManager angezeigt, hat jedoch keine XML-Zusammenfassung – wahrscheinlich eine kürzlich hinzugefügte Funktion, die noch nicht dokumentiert ist
•    Das Flag skipNextDelta in MouseDevice ist gesetzt, wird jedoch nie gelesen, was bedeutet, dass der Delta-Sprung im ersten Frame nach einem Cursor-Moduswechsel noch nicht unterdrückt wird
•    CursorMode.Confined und CursorMode.ConfinedHidden fallen beide auf Silk.NET Normal(int) / Hidden zurück – die tatsächliche Fensterbegrenzung ist noch nicht implementiert.

---

## Zukünftige Ideen

•    Unterstützung für Hot-Plugging von Gamepads (derzeit wird nur das erste bei der Initialisierung erkannte Gamepad verwendet).
•    IsKeyReleased(KeyCode), IsMouseButtonPressed/Released und GetScrollDelta() direkt im InputManager verfügbar machen, um die Konsistenz mit den vorhandenen Shortcut-Methoden zu gewährleisten
•    Das Laden von InputRegistry-Aktionen aus einer Konfigurationsdatei ermöglichen, um vom Benutzer neu zuweisbare Bindungen zu unterstützen
•    Unterstützung für mehrere Gamepads hinzufügen, indem GamepadDevice zu einem listenbasierten Modell erweitert wird