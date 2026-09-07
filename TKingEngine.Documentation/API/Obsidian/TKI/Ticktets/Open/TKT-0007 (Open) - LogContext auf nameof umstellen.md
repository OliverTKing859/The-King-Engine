# Ticket

- Name: LogContext auf nameof umstellen
    
- Datum: 07.09.2026
    
- Typ: Fixed Ticket
    

---

# Data

- Thema: Verwendung von `nameof()` für `LogContext`.
    
- Bug: Klassen verwenden aktuell teilweise hart codierte Klassennamen als String.
    

---

# Info

- Fehler:
    
    ```csharp
    private static readonly string LogContext = "ClassName";
    ```
    
- Aufgabe:  
    Alle entsprechenden `LogContext`-Definitionen von hart codierten Klassennamen auf `nameof()` umstellen.
    
    Beispiel:
    
    ```csharp
    private static readonly string LogContext = "ClassName";
    ```
    
    soll zu:
    
    ```csharp
    private static readonly string LogContext = nameof(ClassName);
    ```
    
- Referenzen:
    
    - Bestehende `LogContext`-Definitionen in der Solution.
        

---

# Goal

- Ziel:  
    Alle `LogContext`-Definitionen, die den Namen ihrer eigenen Klasse als String enthalten, verwenden `nameof(ClassName)` statt eines hardcodierten Strings.
    

---

# Addition

- Zusatz Informationen:
    
    - Ausschließlich diese Änderung durchführen.
        
    - Keine weiteren Refactorings.
        
    - Keine Änderungen an anderen Log-Strings.
        
    - Keine Architekturänderungen.
        
    - Keine neuen Abstraktionen.