---
Datum: 19.08.2026
tags:
  - Logger
  - Exception
  - Prompt
---

# Prompt 1

Prüfe die folgende C#-Klasse ausschließlich hinsichtlich **Logger- und Exception-Architektur**.

Achte dabei auf:

- Sind die vorhandenen Logger-Level (`Trace`, `Debug`, `Info`, `Warn`, `Error`, `Fatal`) sinnvoll gewählt?
    
- Fehlen relevante Logs oder sind vorhandene Logs unnötig?
    
- Sollten bestimmte Stellen eine Exception werfen?
    
- Sind vorhandene `try/catch` sinnvoll oder unnötig?
    
- Wird eine Exception nur geloggt und anschließend mit `throw` weitergereicht? Falls ja, prüfen, ob der `catch` entfernt werden sollte.
    
- Kann ein Fehler hier behandelt werden, oder sollte die Exception an eine höhere System-/Lifecycle-Grenze weitergereicht werden?
    
- Ist ein Fehler `Error` oder `Fatal`?
    
- Prüfe im Constructor alle extern übergebenen, zwingend erforderlichen Dependencies. Falls relevant, soll `ArgumentNullException.ThrowIfNull(...)` verwendet werden.
    
- Verwende `ThrowIfNull` nicht für Objekte, die innerhalb des Constructors selbst erzeugt werden.
    
- Verwende passende Argument-Exceptions, wenn übergebene Werte ungültig sind.
    

### Grundregeln

`Debug` = relevante Entwicklerinformation  
`Trace` = detaillierte Diagnose  
`Info` = wichtiger normaler Ablauf  
`Warn` = ungewöhnlich, aber weiterarbeitbar  
`Error` = konkrete Operation fehlgeschlagen, System kann weiterarbeiten  
`Fatal` = System kann nicht sinnvoll weiterarbeiten  
`try/catch` = nur wenn an dieser Stelle sinnvoll reagiert oder recovered werden kann  
`throw` = wenn der definierte Ablauf nicht erfüllt werden kann

**Wichtig:** Nicht automatisch Logging, Exceptions oder `try/catch` hinzufügen. Wenn der bestehende Code bereits korrekt ist, nichts ändern.

Gib mir anschließend kurz:

1. **Was ist bereits korrekt?**
    
2. **Was sollte geändert werden?**
    
3. **Warum?**
    
4. **Konkrete Codeänderung**, falls erforderlich.
    

Behalte den bestehenden Coding-Stil und die Architektur der TKingEngine bei.

Alles soweit verstanden?

---

# Prompt 2


Hier ist/sind meine Klassen: "  ". 

'Klasse'
''Interface, Abstraction, Struct, Union' (falls zusammenhängend)'