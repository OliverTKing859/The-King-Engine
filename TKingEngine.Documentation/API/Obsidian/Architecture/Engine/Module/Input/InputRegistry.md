---
Datum: 30.07.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputContext]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputState]]"
  - "[[InputSubsystem]]"
Tags:
  - Documentation
  - Module
  - Input
---

# 📜 Input-Registry & Input-Context Management

Die Klasse `InputRegistry`, die Schnittstelle `IInputRegistry` sowie die Datenstruktur `InputContextHandle` bilden das zentrale Registrierungs-, Verwaltungs- und Auswertungsnetzwerk für Input-Action-Maps innerhalb des Input-Moduls der TKingEngine.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules` / `Abstractions`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Module.Input.API`
        
    * **Implementierung**: `TKingEngine.Modules.Input.Registry`
        
    * **Handles**: `TKingEngine.Abstractions.Module.Input.Context.Handle`
        

### ❓ Warum existiert diese Klasse?

Die Klasse `InputRegistry` existiert als zentraler Speicher- und Orchestrierungspunkt für Input-Action-Maps. Sie entkoppelt die Setup-Phase (Registrierung und Konfiguration von Bindings) von der eigentlichen Laufzeit-Abfrage und stellt sicher, dass Input-Maps in einer deterministischen, prioritätsbasierten Reihenfolge verarbeitet werden. 

`InputContextHandle` ist eine unveränderliche Wertstruktur, die Kontextnamen typisiert kapselt und verhindert, dass beliebige Strings als Kontext-Referenzen verwendet werden. Aktuell basiert die Identifikation weiterhin intern auf Strings.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputRegistry` – *Vertrag zur Registrierung und Verwaltung von Input-Action-Maps während der Setup-Phase.*
        
* **Klasseneigenschaften**:
    
    * `InputRegistry`: `sealed` (Kann nicht vererbt werden).
        
    * `InputContextHandle` wird als Parameter für zukünftige Kontextregistrierung verwendet. Aktuell besitzt die Registry keine interne Speicherung von Kontextbindungen.
        
* **Abhängigkeiten & Assoziationen**:
    
    * `InputActionMap` – *Wird von der Registry instanziiert, verwaltet, sortiert und evaluiert.*
        
    * `InputAnalyzer` – *Wird der `Process`-Methode übergeben, um Hardware-Input-Zustände auszuwerten.*
        
    * `InputAction` – *Kann über die Registry abgefragt werden (`GetAction`).*
        

#### **Schnittstellen-Dokumentationen**

##### `IInputRegistry`

Definiert die öffentliche Schnittstelle für das Erstellen und Abfragen von `IInputActionMap`-Instanzen.

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur wurde gewählt, um Setup-Schnittstellen (`IInputRegistry`) strikt von Laufzeit-Abfrage-Schnittstellen (`IInput`) zu trennen (Layer Isolation). Die Nutzung eines geglätteten Arrays/List-Caches mit einem `dirty`-Flag vermeidet unnötige Sortieroperationen und Allokationen im Hot-Path des Engine-Loops.

* **Deterministische Sortierung:** Neben der Priorität wird ein monoton steigender Zähler (`creationCounter`) verwendet, damit Maps bei gleicher Priorität deterministisch nach der Erstellungsreihenfolge ausgewertet werden.
    
* **Alternative:** Direkte Abfrage ohne zentrale Registry hätte zu unvorhersehbaren Ausführungsreihenfolgen und schwächerer Kapselung geführt.
    

### ❓ Fehlerverhalten?

* Wenn bei `CreateMap` der Parameter `name` `null`, leer oder nur aus Whitespace besteht, loggt die Registry einen Fehler über `ILogger` und wirft eine `ArgumentException`.
    
* Wenn eine Map mit einem bereits existierenden Namen erneut registriert werden soll, wird eine Warnung geloggt und die bereits bestehende `InputActionMap`-Instanz zurückgegeben.
    
* Bei der Suche nach Maps (`GetMap`) oder Actions (`GetAction`) wird `null` zurückgegeben, wenn das jeweilige Element nicht existiert.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`InputRegistry` speichert registrierte `InputActionMap`-Instanzen in einem Dictionary (`maps`). Sobald neue Maps hinzugefügt werden, wird das Flag `dirty` auf `true` gesetzt. Bei Aufruf der `Process`-Methode prüft die Klasse das `dirty`-Flag und sortiert die Maps bei Bedarf neu in `sortedMaps` ab. Anschließend iteriert sie durch alle aktiven Maps und lässt diese vom `InputAnalyzer` auswerten.

### ❓ Welche Prozesse führt sie aus?

1. **CreateMap:** Validiert den Namen, prüft auf Duplikate, instanziiert eine `InputActionMap` mit fortlaufendem `creationCounter`, speichert sie im Dictionary und markiert den Cache als `dirty`.
    
2. **GetMap / GetAction:** Ermöglicht den gezielten Zugriff auf registrierte Maps und deren Aktionen.
    
3. **RegisterContext:** Stellt die zukünftige API für die Verbindung zwischen InputContextHandle und InputActionMaps bereit. Die aktuelle Implementierung besitzt noch keine Speicherlogik.
    
4. **Process:** Sortiert bei `dirty = true` die Maps absteigend nach Priorität (und aufsteigend nach `CreationIndex`) und führt die `Evaluate`-Methode der aktiven Maps aus. Bricht die Iteration ab, sobald eine Map das Signal als verbraucht (`consumed == true`) meldet.
    
5. **Clear:** Ruft `Destroy()` für alle gespeicherten Maps auf und leert die internen Listen/Dictionaries.
    
* **Was darf sie nicht tätigen?**: Sie darf nicht außerhalb des Hauptthreads aufgerufen werden und führt keine direkte Hardware-Input-Abfrage ohne `InputAnalyzer` durch.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie verwaltet und orchestriert die Action-Maps für das gesamte Input-Modul.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Lebensdauerverwaltung und Speicherung aller Input-Action-Maps.
        
    * Garantieren einer deterministischen Sortierung nach Priorität und Erstellung.
        
    * Weitergabe der Frame-Evaluierung an die aktiven Maps im Hauptthread-Loop.
        
    * Bereitstellung der API-Struktur für zukünftiges Context-Binding. Die tatsächliche Kontextverwaltung ist noch nicht implementiert.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die direkte Auswertung von Hardware-Tasten (Aufgabe des `InputAnalyzer`).
        
    * Die Registrierung einzelner Keybindings innerhalb einer Map (Aufgabe der `InputActionMap`).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * String-Identifikatoren und Prioritätswerte (`int priority`) in `CreateMap`.
        
    * `InputContextHandle` und String-Arrays in `RegisterContext`.
        
    * `RegisterContext` akzeptiert aktuell Daten, verarbeitet oder speichert diese jedoch noch nicht.
        
    * `InputAnalyzer` Instanz in der `Process`-Methode.
        
* **Output**:
    
    * `IInputActionMap` / `InputAction` Instanzen oder `null`.
        
    * `InputContextHandle.ToString()` liefert ein formatiertes Diagnosestring (`Context:{Name}`).
        
* **Datenfluss**: Map-Konfigurationen fließen bei der Erstellung in die Registry, werden intern nach Priorität strukturiert und verarbeiten pro Frame die vom `InputAnalyzer` bereitgestellten Hardware-Zustände.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**: Die Registry ist für Single-Threaded Engine-Ausführung ausgelegt. Paralleler Zugriff wird nicht unterstützt.
    

### ❓ Hat es besondere Performance Regeln?

* Das Sortieren der Maps findet nur statt, wenn das `dirty`-Flag durch das Hinzufügen einer neuen Map gesetzt wurde.
    
* Die Methode `GetAction` ist als Bequemlichkeitsabfrage gekennzeichnet und sollte nicht innerhalb von Performance-kritischen Hot-Loops verwendet werden.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* `InputRegistry` erfordert eine gültige `ILogger`-Instanz bei der Konstruktion.
    
* `Process` setzt eine funktionstüchtige `InputAnalyzer`-Instanz voraus.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Deterministische Ausführungsreihenfolge. Maps mit höherer Priorität werden immer zuerst ausgewertet. Bei gleicher Priorität entscheidet die Erstellungsreihenfolge (`CreationIndex`).
    
* **Invariante**: Ein Map-Name ist innerhalb der Registry eindeutig.
    

---

## 🩷 Cycle

*Nicht relevant.* (Die Klasse ist ein zentrales Register/Modul-Komponente und durchläuft nicht selbst die definierten Orchestrator- oder Engine-Lifecycle-Phasen).

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den Daten- und Auswertungsfluss im Engine-Loop:

```mermaid
graph TD
    InputAnalyzer --> InputRegistry.Process
    InputRegistry.Process --> CheckDirtyCache
    CheckDirtyCache --> SortedMaps
    SortedMaps --> EnabledMapEvaluation
    EnabledMapEvaluation --> InputActionMap.Evaluate
    InputActionMap.Evaluate -->|Consumed=true| StopPropagation
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    IInputRegistry .->|implementiert| InputRegistry
    InputRegistry -->|erstellt und speichert| InputActionMap
    InputRegistry -->|verwendet| InputContextHandle
    InputRegistry -->|verarbeitet im Loop| InputAnalyzer
    InputActionMap -->|enthält| InputAction
```

* **Classes & Structs**:
    
    * `InputRegistry`
        
    * `InputContextHandle`
        
    * `InputActionMap`
        
    * `InputAction`
        
    * `InputAnalyzer`
        
* **Interfaces**:
    
    * `IInputRegistry`
        
    * `IInputActionMap`
        

---
