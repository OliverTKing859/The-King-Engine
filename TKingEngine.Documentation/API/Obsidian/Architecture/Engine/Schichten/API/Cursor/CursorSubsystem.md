---
Datum: 30.07.2026
Siehe auch:
  - "[[CursorFacade]]"
  - "[[CursorManager]]"
  - "[[CursorState]]"
Tags:
  - Documentation
  - Module
  - Cursor
  - PublicAPI
  - TKE
---

# 🗝️ Unified Cursor Abstraction (Public API) (`ICursor`)

Das Interface `ICursor` bildet die High-Level-API-Schnittstelle zur Steuerung von Sichtbarkeit und Verhalten des Systemcursors über verschiedene Module hinweg.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Abstractions`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Module.Cursor.API`
        
    * **Implementierung**: `TKingEngine.Modules.Cursor.Facade.CursorFacade`
        

### ❓ Warum existiert diese Klasse?

Das Interface existiert als öffentlicher Vertrag zwischen Cursor-System und konsumierenden Modulen. Es ermöglicht eine plattformunabhängige Nutzung, ohne konkrete Backend-Implementierungen offenzulegen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `ICursor` – *High-Level-API-Vertrag für die Cursor-Steuerung.*
        

* **Abhängigkeiten / Assoziierte Typen**:
    
    * `CursorMode` – *Aufzählungstyp/Modus zur Festlegung des Cursor-Verhaltens.*
        

#### **Schnittstellen-Dokumentationen**

##### `ICursor`

* `void SetCursorMode(CursorMode cursorMode)` – *Setzt den aktiven Ausführungsmodus des Cursors.*
    
* `CursorMode GetCursorMode()` – *Liest den aktuell aktiven Cursor-Modus aus.*
    

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur entkoppelt High-Level-Modulaufrufe von der konkreten Backend-Hardware- und Plattform-Implementierung.

* **Gründe für das Design:**
    
    * **Entkopplung & Kapselung:** Die High-Level-Module interagieren ausschließlich mit `ICursor`, während die konkrete Treiber- und Backend-Details können durch nachgelagerte Implementierungen gekapselt werden.
        
    * **Plattformunabhängigkeit:** Ermöglicht die Bereitstellung unterschiedlicher Backend-Implementierungen ohne Änderung der konsumierenden Anwendungslogik.
        

### ❓ Fehlerverhalten?

Im Schnittstellenvertrag sind keine expliziten Fehlerbehandlungen oder Exceptions definiert.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Als Interface definiert `ICursor` keinen eigenen Ausführungscode. Methoden bereitstellt, über die Implementierungen das Setzen und Abrufen des `CursorMode` ermöglichen.

### ❓ Welche Prozesse führt sie aus?

1. **SetCursorMode:** Stellt einen Vertrag bereit, über den eine Implementierung einen neuen `CursorMode` anwenden kann.
    
2. **GetCursorMode:** Fragt den aktuellen Zustand (`CursorMode`) ab.
    
* **Was darf sie nicht tätigen?**: Das Interface darf keine direkte Low-Level-Hardwareansteuerung oder Backend-Infrastrukturlogik implementieren.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellt einen Vertrag für abnehmende Module und konkrete Implementierungen bereit.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Bereitstellung einer einheitlichen, öffentlichen Schnittstelle für die Cursorsteuerung.
        
    * Definition der Operationen zum Lesen und Ändern des `CursorMode`.
        

* **Ausdrücklich nicht verantwortlich für**:
    
    * Die konkrete Umsetzung der Cursor-Anzeige auf OS- oder Hardware-Ebene.
        
    * Das Verwalten von Backend-Devices (Aufgabe von `ICursorDevice`).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `CursorMode cursorMode` in `SetCursorMode()`.
        
* **Output**:
    
    * `CursorMode` als Rückgabewert von `GetCursorMode()`.
        
* **Datenfluss**: `CursorMode`-Werte werden entgegengenommen, um den Zustand zu ändern, oder als Rückgabe zur Abfrage des aktuellen Zustands geliefert.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Das Thread-Verhalten ist im Interface nicht spezifiziert und hängt von der konkreten Implementierung ab.
    

### ❓ Hat es besondere Performance Regeln?

* Das Interface verursacht selbst keine Performancekosten. Die Laufzeit hängt von der Implementierung ab.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Eine konkrete Implementierung von `ICursor` muss im DI-Container oder Systemkontext bereitgestellt werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: `GetCursorMode()` liefert den von der Implementierung bereitgestellten aktuellen `CursorMode`-Wert.
    

---

## 🩷 Cycle

* Nicht relevant.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Caller / Module ➔ ICursor API ➔ CursorFacade ➔ CursorState ➔ Backend Implementation (optional)

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Consumer[Modules / Callers] -->|calls| ICursor[ICursor API]
    
    ICursor -->|uses| CursorMode[CursorMode]
    
    CursorFacade[CursorFacade] -->|implements| ICursor
    CursorFacade -->|delegates| CursorState[CursorState]
````

* **Interfaces**:
    
    * `ICursor`
        
    * `ICursorDevice`
        
* **Enums / Data Types**:
    
    * `CursorMode`
          

---
