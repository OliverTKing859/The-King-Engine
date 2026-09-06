# Ticket

- **Name:** Restore Long Press Input
    
- **Datum:** 06.09.2026
    
- **Typ:** Fixed Ticket
    

---

# Data

- **Thema:** Cursor System / Module Lifecycle
    
- **Bug:** Der Cursor-Lifecycle verhält sich während der Runtime nicht mehr korrekt.
    

---

# Info

- **Fehler:** Das Cursor-System wird zwar erfolgreich initialisiert und die Engine startet, jedoch arbeitet der Cursor während der Runtime nicht mehr zuverlässig mit dem aktuell erwarteten Modulzustand zusammen.
    
- **Aufgabe:** Untersuche den bestehenden Cursor-Modul-Lifecycle und ermittle die Ursache für das fehlerhafte Runtime-Verhalten. Behebe den Fehler, ohne bestehende Funktionalität oder Architektur unnötig zu verändern.
    
- **Referenzen:** Bestehender Cursor-Modul-Lifecycle, Runtime-Ausführung und Cursor-System.
    

---

# Goal

- **Ziel:** Der Cursor soll während der gesamten Runtime mit dem korrekten und aktuell gültigen Modulzustand arbeiten.
    
- Alle Lifecycle-Phasen müssen konsistent miteinander funktionieren.
    
- Initialisierung, Runtime-Ausführung und anschließende Freigabe dürfen keine voneinander abweichenden oder veralteten Zustände hinterlassen.
    

---

# Addition

- **Zusatzinformationen:** Die Ursache ist nicht vorgegeben.
    
- Analysiere den vollständigen Lifecycle des Cursor-Moduls und insbesondere die Übergänge zwischen den einzelnen Phasen.
    
- Überprüfe dabei auch, ob Runtime-Registrierungen und die vom Modul gehaltenen Referenzen während des gesamten Modul-Lifecycles konsistent bleiben.
    
- Vermeide unnötige Änderungen an Architektur oder öffentlichen APIs.
    
- Die Lösung soll sich vollständig in den bestehenden Lifecycle und die bestehende Ownership-Struktur einfügen.