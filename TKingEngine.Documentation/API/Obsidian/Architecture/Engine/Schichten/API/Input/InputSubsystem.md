---
Datum: 30.07.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputActionMap]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
Tags:
  - Documentation
  - Module
  - Input
  - PublicAPI
  - TKE
---

# 🗝️ Unified Input Abstraction Subsystem (Public API) (`IInput`)

Die API-Interfaces `IInput`, `IInputRegistry`, `IInputContextService`, `IInputMouseState`, `IInputScrollState` und `IInputMouseDeltaResetControl` bilden das öffentliche API-Gateway des Input-Moduls. Sie abstrahieren rohe Hardware-Eingaben in semantische Aktionen und stellen direkte Low-Latency-Mauszustände für Unter-Systeme wie Kameras und Benutzeroberflächen bereit.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Abstractions`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Module.Input.API`
        
    * **Implementierung**: Nicht relevant (In der Abstraktionsschicht als reine Interfaces definiert).
        

### ❓ Warum existiert diese Klasse?

Diese Interfaces existieren, um das zentrale API-Gateway für Gameplay-Systeme bereitzustellen. Sie entkoppeln die Anwendungslogik von physischen Peripheriegeräten, bieten eine Registrierungs- und Konfigurationsschnittstelle für Input-Action-Maps, ermöglichen die Steuerung von Eingabekontexten bei Zustandswechseln und stellen hochfrequente, echtzeitnahe Mauszustände ohne den Overhead der semantischen Action-Pipeline bereit. Während diskrete Eingaben über Action Maps verarbeitet werden, stehen kontinuierliche Gerätezustände (z. B. Mausposition und Scrollrad) direkt ohne semantische Auswertung zur Verfügung.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInput` – *Zentrales High-Level-Interface, das folgende Abstraktionen vereint:*
        
        * `IInputQuery` – *Interface für Laufzeit-Input-Abfragen.*
            
        * `IInputRegistry` – *Setup-Interface zur Verwaltung und Erstellung von Action Maps.*
            
        * `IInputContextService` – *Interface zur Registrierung und Aktivierung von Input-Kontexten.*
            
        * `IInputMouseState` – *Read-Only Schnittstelle für Mausposition und Delta-Vektoren.*
            
        * `IInputScrollState` – *Read-Only Schnittstelle für Mausrad-Scroll-Delta-Vektoren.*
            
        * `IInputMouseDeltaResetControl` – *Steuerungsschnittstelle zum Zurücksetzen/Unterdrücken von Maus-Deltas.*
            
* **Rückgabewerte & Parameter in Methoden**:
    
    * `IInputActionMap` – *Wird von `IInputRegistry.CreateMap()` und `GetMap()` zurückgegeben.*
        
    * `InputContextHandle` – *Wird in `IInputContextService` zur Identifikation von Kontexten verwendet.*
        
    * `Vec2D<double>` – *Datentyp für Mausposition, Maus-Delta und Scroll-Delta.*
        
    *` InputActionHandle` – Wird über `IInputQuery` für performante Laufzeitabfragen verwendet.

#### **Schnittstellen-Dokumentationen**

##### `IInput`
Zentrales API-Gateway für Gameplay-Systeme, das die Unter-Interfaces `IInputQuery`, `IInputRegistry`, `IInputContextService`, `IInputMouseState`, `IInputScrollState` und `IInputMouseDeltaResetControl` kombiniert.

##### `IInputRegistry`
Setup-Schnittstelle zur Erstellung und Verwaltung von Action Maps mit Prioritätssteuerung.

##### `IInputContextService`
Verwaltungsschnittstelle zum Registrieren, Aktivieren und Deaktivieren gruppierter Action-Map-Zustände.

##### `IInputMouseState`
Echtzeit-Schnittstelle zur direkten Abfrage von Mausposition und -bewegung.

##### `IInputScrollState`
Echtzeit-Schnittstelle zur Abfrage von Mausrad-Scroll-Deltas.

##### `IInputMouseDeltaResetControl`
Infrastrukturschnittstelle zur Unterdrückung künstlicher Maus-Spikes bei Fokus- oder Positionierungsänderungen.

### ❓ Warum wurde diese Architektur entschieden?

Die Schnittstellen wurden getrennt und über `IInput` zusammengeführt, um Setup-Phasen (Konfiguration via `IInputRegistry`) klar von der Laufzeit-Evaluierung (`IInputQuery`, `IInputMouseState`) zu trennen.

* **Gründe für das Design:**
    
    * **Entkopplung:** Hardware-Eingaben werden von der Gameplay-Logik isoliert.
        
    * **Flexibilität:** Bietet performante, typ- und handle-basierte Zugriffe für Core-Gameplay-Loops sowie string-basierte Zugriffe für Tools und Skripte.
        
    * **Low-Latency Direct Access:** Bypasst die semantische Pipeline für hochfrequente Daten wie Kamera- oder Cursorsteuerung (`IInputMouseState`, `IInputScrollState`).
        

### ❓ Fehlerverhalten?

* **Fehlerbehandlung:** In den Schnittstellendefinitionen ist keine explizite Fehlerbehandlung enthalten. 
    
* **Rückgabewerte bei Nichtfinden:** `IInputRegistry.GetMap(string name)` gibt bei Nichtexistenz einer Action-Map `null` zurück.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Da es sich um reine Interface-Verträge handelt, definieren die Schnittstellen die Methoden- und Property-Signaturen für das Input-Modul:

* `IInputRegistry` erlaubt das Erstellen (`CreateMap`) und Abrufen (`GetMap`) von `IInputActionMap`-Instanzen.
    
* `IInputContextService` verwaltet Kontexte (`RegisterContext`, `EnableContext`, `DisableContext`), um verknüpfte Action-Maps gesammelt ein- oder auszuschalten.
    
* `IInputMouseState` und `IInputScrollState` bieten schreibgeschützte Eigenschaften (`Position`, `MouseDelta`, `ScrollDelta`) für den direkten Datenabruf.
    
* `IInputMouseDeltaResetControl` bietet die Methode `DeltaPositionReset()`, um ungewollte Bewegungs-Spikes im nächsten Frame zu unterdrücken.
    

### ❓ Welche Prozesse führt sie aus?

1. **Map Creation & Retrieval:** `CreateMap(string, int)` erzeugt eine Map mit Namens-ID und Priorität; `GetMap(string)` sucht eine existierende Map.
    
2. **Context Lifecycle:** `RegisterContext` verbindet einen `InputContextHandle` mit Map-Namen. `EnableContext` und `DisableContext` schalten diese Maps im Pipeline-Ablauf aktiv oder inaktiv.
    
3. **State Polling:** Bietet direkten Lesezugriff auf Position und Delta-Vektoren für Maus und Scrollrad.
    
4. **Delta Suppression:** `DeltaPositionReset()` Unterdrückt die Delta-Berechnung für den unmittelbar folgenden Frame, um künstliche Bewegungsspitzen nach Cursor-Warps oder Fokuswechseln zu verhindern.
    
* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Bietet Verträge für das Input-Subsystem zur Nutzung durch Gameplay-Systeme, Kameras und UIs.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Definition des öffentlichen Vertrages für das gesamte Input-System.
        
    * Definition des öffentlichen Vertrags für Registrierungs- und Steuerungsmethoden für Maps und Kontexte.
        
    * Definition des öffentlichen Vertrags für direkten Echtzeit-Eigenschaften für Maus- und Scrollzustände.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Konkrete Auswertung roher Hardware-Events.
        
    * Interne Ausführung der Input-Processing-Pipeline.
        
    * Speicherverwaltung der registrierten Action Maps.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `string name`, `int priority` an `IInputRegistry.CreateMap`.
        
    * `InputContextHandle handle`, `params string[] mapNames` an `IInputContextService.RegisterContext`.
        
    * `InputContextHandle handle` an `EnableContext` / `DisableContext`.
        
* **Output**:
    
    * `IInputActionMap` / `IInputActionMap?` von `CreateMap` und `GetMap`.
        
    * `Vec2D<double>` von `Position`, `MouseDelta` und `ScrollDelta`.
        
* **Datenfluss**: Aufrufer übergeben Konfigurationsdaten und Handles an die Registrierungs- und Kontext-Methoden. Bei Eigenschafts-Abfragen fließen `Vec2D<double>` Vektoren direkt aus dem internen Zustand des Moduls an den Aufrufer.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Thread-Sicherheit wird durch diese Interfaces nicht garantiert. Implementierungen können auf den Engine-Mainthread beschränkt sein.
    

### ❓ Hat es besondere Performance Regeln?

* Handle-basierter Zugriff über Schnittstellen ist allokationsfrei und für Aufrufe innerhalb der Haupt-Gameplay-Schleife optimiert.
    
* Lese-Eigenschaften für Maus- und Scroll-Zustände umgehen die semantische Auswertungspipeline, um geringe Latenzzeiten zu gewährleisten.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* `RegisterContext` erfordert ein gültiges `InputContextHandle` sowie zugehörige Map-Namen.
    
* Maps sollten über `IInputRegistry` konfiguriert werden, bevor sie über Kontexte aktiviert werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* `ScrollDelta` setzt sich am Ende jedes Frame-Cycles automatisch auf Null zurück (gemäß Schnittstellendokumentation).
    
* Kontexte verhalten sich in der Laufzeitauswertung additiv, bis sie explizit über `DisableContext` deaktiviert werden.
    
* Alle Zustandseigenschaften (`Position`, `MouseDelta`, `ScrollDelta`) sind ausschließlich lesbar und können nicht direkt verändert werden.
      

---

## 🩷 Cycle

Nicht relevant. (Es handelt sich um API-Schnittstellen ohne eigene Lifecycle- oder Orchestrator-Phasen).

---

## 🐍 Pipeline

Nicht relevant.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    IInput .-> IInputQuery
    IInput .-> IInputRegistry
    IInput .-> IInputContextService
    IInput .-> IInputMouseState
    IInput .-> IInputScrollState
    IInput .-> IInputMouseDeltaResetControl
    
    IInputQuery --> InputActionHandle
    IInputRegistry -->|erstellt / liefert| IInputActionMap
    IInputContextService -->|verwendet| InputContextHandle
    IInputMouseState -->|liefert| Vec2D
    IInputScrollState -->|liefert| Vec2D
````

* **Interfaces**:
    
    * `IInputQuery`
        
    * `IInputRegistry`
        
    * `IInputContextService`
        
    * `IInputMouseState`
        
    * `IInputScrollState`
        
    * `IInputMouseDeltaResetControl`
        
    * `IInputActionMap`
        
* **Structs / Handles / Data Types**:
    
    * `InputContextHandle`
        
    * `Vec2D<double>`
        

---
