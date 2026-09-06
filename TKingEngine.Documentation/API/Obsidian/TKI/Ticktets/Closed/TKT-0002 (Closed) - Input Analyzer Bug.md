# Ticket

- Name: Restore Long Press Input
    
- Datum: 06.09.2026
    
- Typ: Fixed Ticket
    

---

# Data

- Thema: Input System
    
- Bug: Long Press Input funktioniert nicht mehr.
    

---

# Info

- Fehler: Ein Long-Press-Input wird nicht erkannt bzw. löst nicht aus, obwohl der betreffende Input für die erforderliche Dauer gehalten wird.
    
- Aufgabe: Untersuche das bestehende Input-System und ermittle die Ursache dafür, warum Long Press nicht mehr korrekt erkannt wird. Behebe den Fehler, ohne bestehende Input-Funktionen oder die Architektur unnötig zu verändern.
    
- Referenzen: Bestehende Input-API und deren Implementierung.
    

---

# Goal

- Ziel: Long Press soll wieder zuverlässig erkannt und entsprechend seiner vorgesehenen Semantik ausgelöst werden. Andere Input-Zustände und Funktionen müssen weiterhin unverändert funktionieren.
    

---

# Addition

- Zusatz Informationen: Die Ursache ist nicht vorgegeben. Analysiere den bestehenden Code und verfolge den vollständigen Pfad der Long-Press-Verarbeitung, bevor Änderungen vorgenommen werden. Die Lösung soll sich in die bestehende Architektur einfügen.