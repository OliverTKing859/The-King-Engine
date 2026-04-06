# 'Kings Engine' 'DEUTSCH'

## Zweck

Statischer Einstiegspunkt der Engine. Bootstrapped das gesamte System in definierter Reihenfolge und blockiert bis zum Fenster-Close.

---

## Verantwortlichkeiten

•	Erstellung und Konfiguration des windowManager mit WindowSettings
•	Instanziierung der GameLoop (verdrahtet automatisch alle Events)
•	Start der Hauptschleife via windowManager.Run() (blockierend)
•	Finales Dispose des windowManager nach Beendigung

---

## Architektur

---

## Pipeline

[Phase 1: WindowManager.Initialize] -> [Phase 2: GameLoop erstellen (Events verdrahtet)] -> [Phase 3: windowManager.Run() — blockiert] -> [Phase 4: windowManager.Dispose() — Cleanup]

---

## Abhängigkeiten

•	windowManager — Fenster-Erstellung und Hauptschleife
•	WindowSettings — Konfigurationsobjekt (Titel, Auflösung)
•	GameLoop — Event-gesteuerter Spiel-Loop
•	Logger — Start-/Shutdown-Logging

---

## Geplante Implementierungen

•	Keine expliziten TODOs im Code sichtbar

---

## Zukünftige Ideen

•	Konfiguration über externe Datei (JSON/YAML) statt Hardcoded WindowSettings
•	Kommandozeilen-Argumente für Auflösung, Fenstermodus, Debug-Flags
•	Rückgabe eines Exit-Codes für CI/CD-kompatibles Lifecycle-Management