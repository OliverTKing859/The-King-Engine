---
Datum: 12.08.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputDevice]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputActionMap]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputSubsystem]]"
Tags:
  - Documentation
  - Module
  - Input
---

# 🧱 Input Set Maps

Die **`InputMap`** ist der organisatorische Container für zusammengehörige **`InputAction`**-Instanzen innerhalb des Input-Systems der **TKingEngine**. Sie gruppiert semantische Aktionen unter einem gemeinsamen Namen, verwaltet deren Registrierung, kontrolliert ihre Aktivierung und stellt die gemeinsame Evaluation der enthaltenen Actions bereit.

Die Klasse besitzt zusätzlich eine **Priorität** sowie einen **CreationIndex**, wodurch sie für eine deterministische Ordnung innerhalb einer übergeordneten Input-Auswertung vorbereitet ist.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Module → Input → Actions`
    
* **Namespace**:
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Module.Input.Action`
        
    * **Implementierung**: `TKingEngine.Modules.Input.Actions`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um mehrere zusammengehörige `InputAction`-Instanzen unter einem gemeinsamen **Action-Map-Kontext** zu verwalten.

Eine `InputMap` übernimmt dadurch die organisatorische Ebene oberhalb einzelner Actions:

* **Gruppierung** mehrerer `InputAction`-Instanzen.
    
* **Eindeutige Identifikation** der Map über `Name`.
    
* **Priorisierung** der Map über `Priority`.
    
* **Deterministische Ordnung** über `CreationIndex`.
    
* **Aktivierung und Deaktivierung** der gesamten Map.
    
* **Gemeinsame Evaluation** aller enthaltenen Actions.
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputMap` – *Definiert die öffentliche Registrierung und Zustandssteuerung einer Input Action Map.*
        
* **Direkte Klassenbeziehungen**:
    
    * `InputAction` – *Die von der Map verwalteten semantischen Input-Actions.*
        
    * `InputAnalyzer` – *Stellt der Map während der Evaluation den Input-Analysekontext bereit.*
        
    * `InputActionType` – *Definiert beim Registrieren einer Action deren Aktivierungsmodell.*
        
* **Klasseneigenschaften**:
    
    * `sealed` – *Die konkrete `InputMap` kann nicht vererbt werden.*
        

#### **Schnittstellen-Dokumentationen**

##### `IInputMap`

`IInputMap` beschreibt den öffentlichen Vertrag der Action Map.

Der Vertrag umfasst:

* `Name` – eindeutige Identifikation der Map.
    
* `Register(...)` – Registrierung einer Action über Namen und `InputActionType`.
    
* `Enable()` – Aktivierung der Map.
    
* `Disable()` – Deaktivierung der Map.
    

Die Implementierung `InputMap` erweitert diesen Vertrag intern bzw. öffentlich um zusätzliche Verwaltungsoperationen wie `Add(...)`, `GetAction(...)`, `Evaluate(...)` und `Destroy()`.

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur trennt die **semantische Action-Definition** von deren **organisatorischer Gruppierung**.

Eine einzelne `InputAction` beschreibt eine konkrete Eingabehandlung. Die `InputMap` stellt dagegen den gemeinsamen Kontext bereit, in dem mehrere solcher Actions gesammelt, aktiviert und ausgewertet werden.

Die Trennung ermöglicht insbesondere:

* **Gruppenbasierte Zustandssteuerung:** Eine gesamte Map kann aktiviert oder deaktiviert werden, ohne jede enthaltene Action einzeln steuern zu müssen.
    
* **Deterministische Ordnung:** Die Map besitzt mit `Priority` und `CreationIndex` eigene Ordnungsinformationen.
    
* **Schnelle Action-Suche:** Neben der geordneten `List<InputAction>` existiert ein `Dictionary<string, InputAction>` für den Namenszugriff.
    
* **Klare Verantwortungsgrenze:** Die Map verwaltet die Actions, während die eigentliche Action-Logik in `InputAction` verbleibt.
    

Eine konkrete verworfene Alternative ist im bereitgestellten Quellcode nicht dokumentiert.

### ❓ Fehlerverhalten?

Die Klasse verwendet keine allgemeine `try-catch`-Fehlerbehandlung.

* Bei einer Registrierung nach `Destroy()` wird ein Fehler protokolliert und anschließend eine `InvalidOperationException` ausgelöst.
    
* Wird eine bereits vorhandene Action erneut registriert, wird eine Warnung protokolliert und die vorhandene Action zurückgegeben.
    
* Wird eine Action über `Add(...)` zu einer zerstörten Map hinzugefügt, wird eine Warnung protokolliert und die Operation ohne Änderung beendet.
    
* Andere Exceptions aus aufgerufenen Methoden werden nicht innerhalb der `InputMap` abgefangen und daher weitergegeben.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die `InputMap` hält ihre registrierten Actions in zwei internen Strukturen:

* `List<InputAction> actions` – speichert die Actions in ihrer Registrierungsreihenfolge.
    
* `Dictionary<string, InputAction> actionLookup` – ermöglicht einen direkten Zugriff über den Action-Namen.
    

Die interne Methode `AddInternal(...)` hält beide Strukturen synchron.

Die öffentliche Registrierung erfolgt über `Register(...)`. Existiert bereits eine Action mit demselben Namen, wird diese wiederverwendet. Andernfalls wird eine neue `InputAction` erzeugt und der Map hinzugefügt.

Die Map kann über `Enable()` und `Disable()` für die Evaluation freigeschaltet beziehungsweise gesperrt werden.

Während `Evaluate(...)` werden die enthaltenen Actions der Reihe nach gegen den bereitgestellten `InputAnalyzer` ausgewertet.

### ❓ Welche Prozesse führt sie aus?

1. **Register:** Prüft, ob eine Action mit dem angegebenen Namen bereits existiert. Falls nicht, wird eine neue `InputAction` erstellt und registriert.
    
2. **Add:** Nimmt eine bereits erzeugte `InputAction` entgegen und fügt sie der Map hinzu, sofern die Map nicht zerstört wurde und der Name noch nicht vorhanden ist.
    
3. **Lookup:** `GetAction(...)` sucht eine Action anhand ihres Namens über das interne Dictionary.
    
4. **Enable:** Aktiviert die Map für die Evaluation.
    
5. **Disable:** Deaktiviert die Map und verhindert dadurch ihre Evaluation.
    
6. **Evaluate:** Prüft zunächst `IsDestroyed` und `Enabled`. Danach werden alle registrierten Actions in Listenreihenfolge über `InputAnalyzer` ausgewertet. Sobald eine Action `Consumed` meldet, beendet die Map ihre Evaluation und gibt `true` zurück.
    
7. **Clear:** Setzt alle enthaltenen Actions zurück und leert anschließend Liste und Dictionary.
    
8. **Destroy:** Führt `Clear()` aus und versetzt die Map dauerhaft in den Zustand `IsDestroyed`.
    

* **Was darf sie nicht tätigen?**
    
    * Die Map implementiert nicht die eigentliche semantische Logik einer einzelnen `InputAction`.
        
    * Die konkrete Hardware-Analyse erfolgt nicht innerhalb der Map, sondern wird über `InputAnalyzer` an die Actions weitergegeben.
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich selbst?**
    
    * Die Map führt ihre eigene Container-, Zustands-, Registrierungs- und Evaluation-Logik aus.
        
    * Die eigentliche Action-Auswertung wird an die enthaltenen `InputAction`-Instanzen delegiert.
        

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Gruppierung von `InputAction`-Instanzen.
        
    * Eindeutige Registrierung anhand des Action-Namens.
        
    * Verwaltung der internen Action-Strukturen.
        
    * Aktivierung und Deaktivierung der gesamten Map.
        
    * Sequentielle Evaluation der enthaltenen Actions.
        
    * Zurücksetzen und Zerstören der enthaltenen Action-Struktur.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die interne Logik einzelner `InputAction`-Instanzen.
        
    * Die Ermittlung des Hardware-Zustands.
        
    * Die Definition des konkreten `InputActionType`-Verhaltens.
        
    * Die übergeordnete Verwaltung mehrerer Action Maps.
        
* **Welche Aufgaben gehören bewusst anderen Klassen?**
    
    * `InputAction` übernimmt die konkrete Action-Logik und deren Evaluation.
        
    * `InputAnalyzer` stellt den Analysekontext für die Evaluation bereit.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `mapName`, `priority` und `creationIndex` beim Erzeugen der Map.
        
    * `actionName` und `InputActionType` bei `Register(...)`.
        
    * Eine vorhandene `InputAction` bei `Add(...)`.
        
    * Ein `InputAnalyzer` bei `Evaluate(...)`.
        
    * Aktivierungsbefehle über `Enable()` und `Disable()`.
        
* **Output**:
    
    * Eine `IInputAction` beziehungsweise eine bereits vorhandene `InputAction` aus `Register(...)`.
        
    * Eine `InputAction` oder `null` über `GetAction(...)`.
        
    * Ein `bool` über `Evaluate(...)`, das angibt, ob eine Action der Map konsumiert hat.
        
    * Der Zustand `Enabled`.
        
    * Der Zustand `IsDestroyed`.
        
* **Datenfluss**:
    

```text
Register / Add
      ↓
InputMap
      ↓
List<InputAction> + Dictionary<string, InputAction>
      ↓
Evaluate(InputAnalyzer)
      ↓
InputAction.Evaluate(...)
      ↓
Consumed
      ↓
bool
```

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Nicht Thread-Safe.**
    
* Die internen `List`- und `Dictionary`-Strukturen besitzen keine Synchronisation.
    
* Zustandsänderungen wie `Enable()`, `Disable()` und `Destroy()` sind nicht gegen parallelen Zugriff geschützt.
    

### ❓ Hat es besondere Performance Regeln?

* Die Map verwendet zwei interne Speicherstrukturen mit unterschiedlichen Aufgaben:
    
    * `List<InputAction>` für die sequenzielle Evaluation.
        
    * `Dictionary<string, InputAction>` für den direkten Namenszugriff.
        
* Die Evaluation läuft direkt über die bestehende Liste und erzeugt dafür keine zusätzliche Sammlung.
    
* Die interne Anfangskapazität der Strukturen beträgt jeweils `16`.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Eine gültige `ILogger`-Instanz wird beim Erzeugen der Map benötigt.
    
* Die Map muss vor ihrer dauerhaften Zerstörung registriert beziehungsweise mit Actions aufgebaut werden.
    
* Nach `Destroy()` darf keine neue Action mehr über `Register(...)` registriert werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Namenseindeutigkeit:** Innerhalb einer Map existiert maximal eine `InputAction` mit demselben Namen.
    
* **Synchronität der Speicherstrukturen:** Jede registrierte Action wird sowohl in `actions` als auch in `actionLookup` gespeichert.
    
* **Deterministische Evaluation:** Actions werden in der Reihenfolge ihrer Speicherung in `actions` ausgewertet.
    
* **Consumption-Garantie:** Sobald eine ausgewertete Action `Consumed == true` meldet, wird die weitere Evaluation innerhalb dieser Map beendet.
    
* **Deaktivierungs-Garantie:** Eine deaktivierte Map führt keine Action-Evaluation aus.
    
* **Destroyed-Garantie:** Eine zerstörte Map führt keine Evaluation mehr aus und akzeptiert keine neue Registrierung über `Register(...)`.
    
* **Lifecycle-Garantie:** `Destroy()` kann mehrfach aufgerufen werden, ohne die bereits zerstörte Map erneut zu verarbeiten.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Im bereitgestellten Quellcode ist kein vollständiger **Engine-Orchestrator-Cycle** wie `Create`, `Build`, `Config`, `Wired`, `Validate`, `Activate` oder `Runtime` implementiert.

Der erkennbare Lifecycle der Klasse besteht aus:

1. **Initialization**
    
    * Konstruktion der `InputMap`.
        
2. **Registration**
    
    * Registrierung und Hinzufügen von `InputAction`-Instanzen.
        
3. **Runtime Evaluation**
    
    * `Evaluate(InputAnalyzer)` während der laufenden Input-Verarbeitung.
        
4. **Disable / Enable**
    
    * Laufzeitsteuerung der Evaluation.
        
5. **Dispose / Destroy**
    
    * `Clear()` und anschließendes Setzen von `IsDestroyed`.
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Die Klasse verwaltet während der Laufzeit den Zustand ihrer Action-Gruppe und stellt die gemeinsame Evaluation ihrer enthaltenen Actions bereit.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

* Ohne Registrierung enthält die Map keine Actions zur Evaluation.
    
* Bei deaktivierter Map werden die enthaltenen Actions nicht ausgewertet.
    
* Nach `Destroy()` wird keine weitere Registrierung zugelassen und keine weitere Evaluation durchgeführt.
    

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den Datenfluss innerhalb einer `InputMap` während der Registrierung und Laufzeit-Evaluation.

```mermaid
graph TD
    Register[IInputMap.Register] --> Map[InputMap]
    Add[InputAction.Add] --> Map
    Map --> Actions[List<InputAction>]
    Map --> Lookup[Dictionary<string, InputAction>]
    
    Analyzer[InputAnalyzer] --> Map
    Actions --> Evaluate[Action Evaluation]
    Map --> Evaluate
    Evaluate --> Result[Consumed / false]
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

* **Klassen**:
    
    * `InputAction`
        
    * `InputAnalyzer`
        
    * `InputActionType`
        
* **Interfaces**:
    
    * `IInputMap`
        
    * `IInputAction`
        
* **Weitere Dokumentation**:
    
    * `[[InputAction Architektur]]`
        
    * `[[Markdown Architektur]]`
        
    * `[[Markdown Muster]]`
        

---
