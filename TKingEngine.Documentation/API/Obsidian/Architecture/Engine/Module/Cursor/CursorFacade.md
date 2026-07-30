---
Datum: 30.07.2026
Siehe auch:
  - "[[CursorManager]]"
  - "[[CursorState]]"
  - "[[CursorSubsystem]]"
Tags:
  - Documentation
  - Module
  - Cursor
---

# 🧰 Cursor-Facade

Die Klasse `CursorFacade` stellt eine High-Level-Fassade für das Cursor-System bereit und delegiert öffentliche Steuerungsaufrufe an den internen `CursorState`.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Cursor`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Module.Cursor.API`
        
    * **Implementierung**: `TKingEngine.Modules.Cursor.Facade`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als öffentlicher Einstiegspunkt für andere Systeme, um Cursor-Einstellungen über das Engine-Cursor-System abzufragen oder zu ändern. Sie kapselt die interne Zustandsverwaltung und verhindert direkte Abhängigkeiten zu `CursorState`.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `ICursor` – *Öffentliches High-Level-Interface zur Steuerung des Cursor-Verhaltens über verschiedene Module hinweg.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
* **Verwendete / Assoziierte Typen**:
    
    * `CursorState` – *Interner Zustandsträger und Ausführungspunkt für Cursor-Operationen.*
        
    * `CursorMode` – *Typ für die versendeten und abgefragten Cursor-Modi.*
        
    * `ICursorDevice` – *Im Vertrag von `ICursor` erwähnte verwandte Geräteschnittstelle.*
        

#### **Schnittstellen-Dokumentationen**

##### `ICursor`

Das Interface `ICursor` definiert die High-Level-Schnittstelle zur Steuerung der System-Cursor-Sichtbarkeit und des Verhaltens über verschiedene Module hinweg. Es stellt die Methoden `SetCursorMode(CursorMode cursorMode)` und `GetCursorMode()` bereit.

### ❓ Warum wurde diese Architektur entschieden?

Die Fassade kapselt die zugrundeliegende Infrastruktur und Logik ab. Nachgelagerte Systeme interagieren ausschließlich mit dem klaren `ICursor`-Vertrag, wodurch komplexe Details der Zustandsverfolgung und Gerätesteuerung verborgen bleiben und eine Entkopplung erreicht wird.

### ❓ Fehlerverhalten?

Im bereitgestellten Quellcode ist keine explizite Fehlerbehandlung (z. B. `try-catch`) enthalten. Exceptions werden direkt an den Aufrufer weitergegeben.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die `CursorFacade` nimmt bei der Konstruktion eine `CursorState`-Instanz entgegen und speichert diese intern. Bei Aufruf von `SetCursorMode` oder `GetCursorMode` delegiert die Fassade den Aufruf direkt an die entsprechende Methode der zugrundeliegenden `CursorState`-Instanz.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:** Speichert den übergebenen `CursorState` im internen Feld `state`.
    
2. **SetCursorMode:** Delegiert das Aktualisieren des Cursor-Modus und das Zurücksetzen von Deltas an `state.SetCursorMode(mode)`.
    
3. **GetCursorMode:** Fragt den aktiven `CursorMode` über `state.GetCursorMode()` ab und gibt diesen zurück.
    
* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Delegationsaufgaben für nachgelagerte Systeme an die interne `CursorState`-Klasse aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Bereitstellung einer öffentlichen Cursor-API über `ICursor`.
        
    * Weiterleitung von Cursor-Befehlen an `CursorState`.
        
    * Verbergen interner Implementierungsdetails.
        
    * Das Weiterleiten von Modusänderungen und Statusabfragen an `CursorState`.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die konkrete Verwaltung und Speicherung des Zustands (obliegt `CursorState`).
        
    * Die direkte Interaktion mit Hardware- oder Backend-Geräten.
        
    * Speicherung des Cursorzustands
        
    * Lifecycle-Verarbeitung
        
    * Confinement-Berechnung
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `CursorState state` über den Konstruktor.
        
    * `CursorMode mode` in der Methode `SetCursorMode`.
        
* **Output**:
    
    * `CursorMode` als Rückgabewert der Methode `GetCursorMode()`.
        
* **Datenfluss**: Nachgelagerte Systeme übergeben `CursorMode`-Werte an `SetCursorMode`, welche an `CursorState` weitergeleitet werden. `GetCursorMode` liest den aktuellen `CursorMode` aus `CursorState` aus und gibt diesen an den Aufrufer zurück.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Die Klasse besitzt aktuell keine eigene Thread-Synchronisierung. Thread-Sicherheit muss durch den Aufrufer oder durch die darunterliegende `CursorState`-Implementierung gewährleistet werden.
    

### ❓ Hat es besondere Performance Regeln?

* Die Methoden bestehen aus direkten Weiterleitungen ohne zusätzliche Speicherallokationen.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Erfordert eine gültige Instanz von `CursorState` bei der Instanziierung über den Konstruktor.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Implementiert vollständig das `ICursor`-Interface. Leitet Anfragen konsistent an die zugewiesene `CursorState`-Instanz weiter.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Nicht relevant. Die Klasse implementiert keine Orchestrator- oder Lifecycle-Phasen.

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Nicht relevant.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Nicht relevant.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Caller ➔ CursorFacade (ICursor) ➔ CursorState

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Client[Caller / Downstream Systems] -->|ruft auf| ICursor
    CursorFacade -->|implements| ICursor[ICursor Interface]
    CursorFacade -->|delegiert an| CursorState[CursorState]
    CursorFacade -->|nutzt| CursorMode[CursorMode]
```

* **Interfaces**:
    
    * `ICursor`
        
    * `ICursorDevice`
        
* **Klassen & Typen**:
    
    * `CursorFacade`
        
    * `CursorState`
        
    * `CursorMode`
          

--- 
