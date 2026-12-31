---
Datum: 31.07.2026
Siehe auch:
Tags:
  - Documentation
  - Infrastructure
  - Logger
---

# 🖨️ Engine Logging Infrastructure

Das Logging-Subsystem der TKingEngine stellt die zentrale Infrastruktur für die Erfassung, Filterung und Ausgabe von Diagnose- und Laufzeitinformationen über Schnittstellen, Konfigurationen und Konsolen-Implementierungen bereit.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure` / `Abstractions.Infrastructure`
      
* **Namespace**: 
      
    * **Schnittstelle**: `TKingEngine.Abstractions.Infrastructure.Logger`
        
    * **Implementierung**: `TKingEngine.Infrastructure.Logger`
        

### ❓ Warum existiert diese Klasse?

Das Subsystem existiert, um eine vereinheitlichte, strukturierte Diagnoselokalisierung über das `ILogger`-Interface bereitzustellen. Durch die Entkopplung von Schnittstelle (`ILogger`), Konfiguration (`LoggerConfig`), Hilfsmethoden (`LogExtensions`) und konkreter Konsolen-Ausgabe (`ConsoleLogger`) wird eine flexible Laufzeit-Filterung nach Schweregraden (LogLevel) und Kategorien (LogCategory) ermöglicht.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
      
    * `ILogger` – *Vertragsschnittstelle für Diagnose-Logging-Operationen in der Engine.*
        
* **Implementierende Klassen**:
      
    * `ConsoleLogger` – *Konsolenbasierte Implementierung der `ILogger`-Schnittstelle.*
        
* **Hilfsklassen & Konfigurationen**:
      
    * `LoggerConfig` – *Sealed-Konfigurationscontainer für Schwellenwerte und Unterdrückungsregeln.*
        
        * Wird ausschließlich als interner Konfigurationscontainer des `ConsoleLogger` verwendet.
            
    * `LogExtensions` – *Statische Utility-Klasse zur Formatierung von `LogCategory`-Enumerationen.*
        

#### **Schnittstellen-Dokumentationen**

##### `ILogger`

* **Methoden**:
      
    * `Trace(LogCategory category, string context, string message)` – *Gibt Trace-Diagnosemeldungen aus.*
        
    * `Debug(LogCategory category, string context, string message)` – *Gibt Debug-Meldungen für Entwicklungsausgaben aus.*
        
    * `Info(LogCategory category, string context, string message)` – *Gibt Routinemeldungen aus.*
        
    * `Warn(LogCategory category, string context, string message)` – *Gibt Warnmeldungen für nicht-fatale Vorfälle aus.*
        
    * `Error(LogCategory category, string context, string message)` – *Gibt Fehler für behebbare Subsystemausfälle aus.*
        
    * `Error(LogCategory category, string context, string message, Exception ex)` – *Gibt Fehler inklusive Exceptions aus.*
        
    * `Fatal(LogCategory category, string context, string message)` – *Gibt kritische Systemfehler aus.*
        
    * `Fatal(LogCategory category, string context, string message, Exception ex)` – *Gibt kritische Systemfehler inklusive Exceptions aus.*
        
    * `EnableCategory(string category)` – *Aktiviert Diagnoseausgaben einer Kategorie.*
        
    * `DisableCategory(string category)` – *Unterdrückt Diagnoseausgaben einer Kategorie.*
        
    * `Enable(string category, LogLevel level)` – *Aktiviert eine Kombination aus Kategorie und LogLevel.*
        
    * `Disable(string category, LogLevel level)` – *Unterdrückt eine Kombination aus Kategorie und LogLevel.*
        
* **Eigenschaften**:
      
    * `MinimumLevel` (`LogLevel`) – *Mindestschweregrad für die Log-Verarbeitung.*
        
    * `IsEnableDebug` (`bool`) – *Globaler Schalter für Debug-Meldungen.*
        

### ❓ Warum wurde diese Architektur entschieden?

Die Trennung zwischen Vertrag (`ILogger`), Zustand/Regeln (`LoggerConfig`) und konkreter Ausgabe (`ConsoleLogger`) erlaubt eine performante und flexible Steuerung von Log-Meldungen zur Laufzeit.

* **Gründe für das Design:**
      
    * **Entkopplung**: Subsysteme greifen ausschließlich über die Abstraktion `ILogger` auf Logging-Funktionen zu.
        
    * **Konfigurationskapselung**: `LoggerConfig` kapselt die Laufzeitkonfiguration und stellt die Daten für Schwellenwerte sowie Unterdrückungsregeln bereit. Die eigentliche Auswertung erfolgt innerhalb des `ConsoleLogger`.
        
    * **Regelbasierte Filterung**: Nutzt ein `HashSet` für `DisabledRules` in `LoggerConfig`, um Kategorien und Log-Level in O(1)-Zeitkomplexität zu unterdrücken oder freizugeben.
        

### ❓ Fehlerverhalten?

* Im bereitgestellten Quellcode ist keine interne `try-catch`-Behandlung zur Abfaltung von Laufzeitfehlern enthalten.
    
* Exception-Objekte, die an `Error(...)` oder `Fatal(...)` übergeben werden, werden mittels String-Interpolation (`${message}\n{ex}`) an die Ausgabemethoden weitergereicht.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Der `ConsoleLogger` empfängt Log-Aufrufe über die `ILogger`-Schnittstellenmethoden (z. B. `Trace`, `Debug`, `Info`, `Warn`, `Error`, `Fatal`). Diese delegieren an die private Methode `Log(...)`. Die Methode evaluiert nacheinander den globalen Debug-Schalter (`IsEnableDebug`), den Mindestschweregrad (`MinimumLevel`) sowie bereichsspezifische Sperrregeln (`IsBlocked`). Passiert eine Nachricht alle Prüfungen, wird sie farblich formatiert auf der Konsole ausgegeben.

### ❓ Welche Prozesse führt sie aus?

1. **Konvertierung**: `LogExtensions.ToCategoryString()` normalisiert die `LogCategory` in Großbuchstaben. Anschließend ergänzt `ConsoleLogger` den Kontext zum endgültigen Schlüssel `CATEGORY:CONTEXT`, welcher sowohl für die Filterung als auch für die Konsolenausgabe verwendet wird.
    
2. **Kontextualisierung**: Der finale Kategorie-String wird im Format `CATEGORY:CONTEXT` formatiert.
    
3. **Filterprüfung (`Log`)**:
    * Prüfung auf `LogLevel.Debug` bei deaktiviertem `IsEnableDebug`.
        
    * Vergleich des Schweregrads gegen `config.MinimumLevel`.
        
    * Aufruf von `IsBlocked(...)` zur Überprüfung der `DisabledRules` in `LoggerConfig`.
        
4. **Ausgabe**: Übernahme der `ConsoleColor` für die entsprechende Severity, Formatierung des Log-Strings (`[{LEVEL}][{CATEGORY:CONTEXT}] {MESSAGE}`) und Zurücksetzen der Farbe via `Console.ResetColor()`.
    
5. **Regelverwaltung**: `EnableCategory`, `DisableCategory`, `Enable` und `Disable` modifizieren die `DisabledRules`-Sammlung in `LoggerConfig`.
    
* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: `ConsoleLogger` führt Ausgabedienste für aufrufergesteuerte Engine-Subsysteme aus. `LoggerConfig` und `LogExtensions` stellen Hilfsdienste für den Logger bereit.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
      
    * Durchsetzung von Schweregrad- und Kategorieregeln zur Laufzeit.
        
    * Bereitstellung von Logging-Standardschnittstellen für alle Engine-Systeme.
        
    * Farbkodierte Textausgabe auf der Systemkonsole.
        
    * Aufrechterhaltung der Logging-Konfigurationszustände.
        
* **Ausdrücklich nicht verantwortlich für**:
      
    * Log-Persistenz auf Datenträgern oder in Datenbanken.
        
    * Asynchrone Log-Pufferung oder Thread-Queuing.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
      
    * `LogCategory category`, `string context`, `string message`, optional `Exception ex`.
        
    * Steuerungsparameter wie `string category` und `LogLevel level` für Regelanpassungen.
        
* **Output**:
      
    * Formatierter Text-Stream an `System.Console`.
        
    * `string` Repräsentationen via `LogExtensions.ToCategoryString()`.
        
* **Datenfluss**: Parameter werden von der aufrufenden Engine-Komponente über `ILogger` empfangen, durch die Filterlogik von `ConsoleLogger` und `LoggerConfig` geleitet und bei Gültigkeit als String in die Systemkonsole geschrieben.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Nicht explizit als thread-sicher implementiert. Die Aufrufe von `Console.WriteLine` und Farbänderungen sowie Schreiboperationen auf den `HashSet`-Strukturen in `LoggerConfig` erfolgen ohne Synchronisationsmechanismen (z. B. Locks).
    

### ❓ Hat es besondere Performance Regeln?

* Die Regelprüfung basiert ausschließlich auf `HashSet<(string Category, LogLevel? Level)>`, wodurch Kategorie- und Levelfilter durchschnittlich in O(1) überprüft werden.
    
* Frühe Ausstiege (`return`) in der `Log`-Methode verhindern unnötige String-Formatierungen und Konsolenzugriffe, falls Nachrichten unterhalb des Schwellenwerts liegen oder unterdrückt sind.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* `ConsoleLogger` benötigt Zugriff auf `System.Console`.
    
* `LogExtensions` setzt eine gültige `LogCategory`-Enum voraus.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Formatierungsgarantie**: Kategorien-Strings werden über `LogExtensions.ToCategoryString()` und `ToUpperInvariant()` durchgängig in Großbuchstaben umgewandelt und überprüft.
    
* **Farbwiederherstellung**: Nach jederKonsolenausgabe wird `Console.ResetColor()` aufgerufen.
    

---

## 🩷 Cycle

*Nicht relevant.*

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den Kontroll- und Datenfluss einer Logging-Anforderung innerhalb der Konsolen-Logging-Pipeline.

```mermaid
graph TD
    Input[Log Method Call] --> DebugCheck{Level == Debug & !IsEnableDebug?}
    DebugCheck -->|Ja| Drop[Discard Log]
    DebugCheck -->|Nein| MinLevelCheck{Level < MinimumLevel?}
    MinLevelCheck -->|Ja| Drop
    MinLevelCheck -->|Nein| FormatCategory[LogExtensions.ToCategoryString]
    FormatCategory --> BlockCheck{IsBlocked in LoggerConfig?}
    BlockCheck -->|Ja| Drop
    BlockCheck -->|Nein| ConsoleOutput[Console.WriteLine with Severity Color]
```

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```
graph TD
    ConsoleLogger .-> ILogger
    ConsoleLogger --> LoggerConfig
    ConsoleLogger --> LogExtensions
    
    subgraph Abstractions
        ILogger
    end
    
    subgraph Infrastructure
        ConsoleLogger
        LoggerConfig
        LogExtensions
    end
```

* **Interfaces**:
    
    * `ILogger`
        
* **Klassen**:
    
    * `ConsoleLogger`
        
    * `LoggerConfig`
        
    * `LogExtensions`
        

---
