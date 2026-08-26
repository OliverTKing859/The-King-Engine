---
Datum: 30.07.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputDevice]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputSetMaps]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputSubsystem]]"
Tags:
  - Documentation
  - Module
  - Input
---

# 📒 Input Action Map System

Das `Input Map Context System` definiert logische Eingabekontexte innerhalb des Input-Moduls der TKingEngine.

Ein `InputMapContext` beschreibt dabei eine **vollständige Whitelist von Action Maps**, die innerhalb dieses Kontextes an der Input-Auswertung teilnehmen dürfen.

Der `InputMapContextManager` verwaltet die registrierten Kontextdefinitionen und bestimmt über `SetContext()` den aktuell aktiven Kontext.

Die eigentliche Speicherung und Evaluation der Action Maps verbleibt bei der `InputRegistry`.

Das System verwendet dabei **keine individuelle Aktivierungs- oder Deaktivierungslogik für einzelne Maps**. Beim Wechsel des Kontextes wird die bisherige Whitelist vollständig durch die Whitelist des neu ausgewählten Kontextes ersetzt.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Module.Input.Context`, `TKingEngine.Abstractions.Module.Input.API`
        
    * **Implementierung**: `TKingEngine.Modules.Input.Context`
        

### ❓ Warum existiert diese Klasse?

Das Input Map Context System existiert, um die **Teilnahme von Action Maps an der Input-Auswertung anhand logischer Anwendungskontexte zu steuern**.

Ein Kontext definiert dabei nicht den Zustand einzelner Maps, sondern eine vollständige Menge erlaubter Action Maps.

Beispielsweise kann ein Kontext konzeptionell eine bestimmte Kombination von Maps repräsentieren:

* Gameplay-Kontext
    
* Menü-Kontext
    
* UI-Kontext
    

Der Wechsel des Kontextes erfolgt über einen einzigen `SetContext()`-Aufruf.

Dadurch muss der aufrufende Code nicht selbst:

* einzelne Maps aktivieren,
    
* einzelne Maps deaktivieren,
    
* vorherige Zustände zurücksetzen,
    
* oder die aktuelle Map-Whitelist manuell verwalten.
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputMapContextService`
        
        * Öffentlicher Service-Vertrag für die Auswahl und Abfrage des aktuellen Input-Kontextes.
             
    * `IInputMapContext`
        
        * Abstraktion einer unveränderlichen Input-Kontextdefinition.
             
    * `IInputContext`
        
        * API-Vertrag für die Registrierung und Auswahl von Input-Kontexten.
            
* **Klassen / Komponenten**:
    
    * `InputMapContext`
        
        * Interne Implementierung von `IInputMapContext`.
            
        * Speichert den Namen und die zugehörigen Action-Map-Namen.
            
    * `InputMapContextManager`
        
        * Verwaltet registrierte Kontexte und deren Auswahl.
            
    * `InputRegistry`
        
        * Speichert die eigentlichen Action Maps und erhält vom Context Manager die aktuell gültige Map-Whitelist.
             
* **Klasseneigenschaften**:
    
    * `InputMapContext`: `internal sealed`.
         
    * `InputMapContextManager`: `public sealed`.
         
    * `InputMapContextManager` implementiert `IInputMapContextService`.
         

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur trennt die **Definition eines Kontextes**, dessen **Verwaltung** und die **eigentliche Action-Map-Verarbeitung** voneinander.

Ein `InputMapContext` besitzt ausschließlich deklarative Informationen:

* Kontextname.
    
* Zugehörige Action-Map-Namen.
    

Der `InputMapContextManager` übernimmt die Verwaltung und Auswahl dieser Definitionen.

Die `InputRegistry` bleibt ausschließlich für die Action-Map-Verwaltung und deren Evaluation verantwortlich.

Beim Aufruf von `SetContext()` wird die Whitelist des ausgewählten Kontextes an die Registry übertragen.

Dadurch entsteht folgende klare Trennung:

* `InputMapContext` → **Was gehört zu einem Kontext?**
    
* `InputMapContextManager` → **Welcher Kontext ist aktuell ausgewählt?**
    
* `InputRegistry` → **Welche Maps existieren und wie werden sie ausgewertet?**
    

**Alternative:**

Eine individuelle Aktivierungs- und Deaktivierungslogik pro Action Map wäre möglich, würde jedoch zusätzlichen Zustandsaufwand erzeugen und die Verantwortung für den aktuellen Input-Zustand auf mehrere Stellen verteilen.

Das aktuelle Whitelist-Modell ersetzt diesen Zustand durch eine einzige eindeutig definierte Auswahl.

### ❓ Fehlerverhalten?

Das System unterscheidet zwischen ungültigen Argumenten und ungültigen Registrierungszuständen.

* `InputMapContext` validiert seinen Namen und alle übergebenen Map-Namen.
       
* `RegisterContext()` validiert alle referenzierten Action Maps.
       
* Wird eine unbekannte Action Map in einem Kontext referenziert, wird ein `InvalidOperationException` ausgelöst.
       
* Wird ein Kontext mit einem bereits registrierten `InputContextHandle` erneut registriert, wird eine Warnung geloggt und die erneute Registrierung ignoriert.
       
* Wird ein nicht registrierter Kontext über `SetContext()` ausgewählt, wird eine Warnung geloggt und der aktuelle Kontext unverändert beibehalten.
       
* `SetContext()` löst keine Exception aus, wenn der angegebene Kontext nicht existiert.
       
* Es werden keine Exceptions durch `try-catch` unterdrückt oder intern weiterverarbeitet.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Das System besteht aus einer statischen Kontextdefinition und einem Laufzeitmanager.

`InputMapContext` speichert die Action-Map-Namen eines Kontextes unveränderlich nach seiner Erstellung.

`InputMapContextManager` registriert diese Kontextdefinitionen anhand eines `InputContextHandle`.

Bei der Registrierung wird überprüft, ob alle referenzierten Action Maps bereits in der `InputRegistry` existieren.

Bei `SetContext()` wird die zum Handle gehörende Kontextdefinition aufgelöst.

Anschließend übergibt der Manager deren `MapNames` an `InputRegistry.SetMapWhitelist()`.

Die Registry verwendet diese Whitelist während ihrer nächsten `Process()`-Auswertung.

### ❓ Welche Prozesse führt sie aus?

1. **RegisterContext**
       
    * Validiert die übergebene Map-Namen-Liste.
         
    * Prüft, ob der `InputContextHandle` bereits registriert wurde.
         
    * Ignoriert eine doppelte Registrierung.
         
    * Überprüft, ob jede referenzierte Action Map in der `InputRegistry` existiert.
         
    * Erstellt eine unveränderliche `InputMapContext`-Definition.
         
    * Speichert den Kontext anhand seines `InputContextHandle`.
         
2. **SetContext**
    
    * Sucht die Kontextdefinition anhand des `InputContextHandle`.
         
    * Gibt bei einem unbekannten Handle lediglich eine Warnung aus.
         
    * Übergibt bei einem gültigen Kontext dessen `MapNames` an `InputRegistry.SetMapWhitelist()`.
         
    * Aktualisiert anschließend `CurrentContext`.
         
    * Der zuvor ausgewählte Kontext wird damit vollständig ersetzt.
         
3. **InputMapContext**
       
    * Validiert den Kontextnamen.
         
    * Validiert alle Action-Map-Namen.
         
    * Erstellt eine eigene Array-Kopie der übergebenen Map-Namen.
         
    * Stellt die Namen über `IReadOnlyList<string>` bereit.
         
    * Verändert die gespeicherte Definition anschließend nicht mehr.
        
* **Was darf sie nicht tätigen?**
       
    * Der Context Manager erstellt keine Action Maps.
         
    * Er evaluiert keine Input Actions.
         
    * Er fragt keinen Hardware-Zustand ab.
         
    * Er verarbeitet keine Bindings.
         
    * Er verwaltet keine individuellen Map-Aktivierungszustände.
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**
    
    * `InputMapContext` verwaltet ausschließlich seine eigene unveränderliche Kontextdefinition.
         
    * `InputMapContextManager` übernimmt die Kontextverwaltung und delegiert die aktive Map-Whitelist an die `InputRegistry`.
         

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Registrierung von Input-Kontextdefinitionen.
         
    * Eindeutige Zuordnung von `InputContextHandle` zu Kontextdefinitionen.
         
    * Validierung der von einem Kontext referenzierten Action Maps.
         
    * Auswahl des aktuell aktiven Input-Kontextes.
         
    * Bereitstellung des aktuell ausgewählten Kontextes über `CurrentContext`.
         
    * Übergabe der ausgewählten Map-Whitelist an die `InputRegistry`.
         
    * Unveränderliche Speicherung der Map-Namen innerhalb von `InputMapContext`.
         
* **Ausdrücklich nicht verantwortlich für**:
    
    * Erstellung von Action Maps.
         
    * Speicherung von Action Maps.
         
    * Priorisierung von Action Maps.
         
    * Evaluation von Action Maps.
         
    * Hardware-Input-Abfrage.
         
    * Binding-Auswertung.
         
    * Individuelles Aktivieren oder Deaktivieren einzelner Maps.
         

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `InputContextHandle` und `string[] mapNames` über `RegisterContext()`.
         
        * `InputContextHandle` über `SetContext()`.
             
        * Registrierte Action Maps aus der `InputRegistry`.
            
* **Output**:
    
    * `IInputMapContext?` über `CurrentContext`.
         
    * Die ausgewählte `MapNames`-Whitelist wird an `InputRegistry.SetMapWhitelist()` weitergegeben.
         
* **Datenfluss**:
    
    * `RegisterContext()` erhält einen Kontext-Handle und eine Liste von Action-Map-Namen.
        
    * Der Manager validiert die referenzierten Maps und erstellt daraus eine unveränderliche `InputMapContext`-Definition.
        
    * Bei `SetContext()` wird diese Definition anhand ihres Handles aufgelöst.
        
    * Die darin enthaltenen Map-Namen werden anschließend als vollständige Whitelist an die `InputRegistry` übertragen.
        
    * Die Registry berücksichtigt diese Whitelist während ihrer anschließenden Input-Evaluation.
        

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

Im Quellcode ist keine explizite Thread-Safety-Garantie dokumentiert.

Das System verwendet normale `Dictionary`- und Zustandszugriffe und ist daher nicht als thread-sichere Verwaltungsschicht ausgelegt.

### ❓ Hat es besondere Performance Regeln?

* Kontextdefinitionen werden einmalig bei `RegisterContext()` erzeugt.
    
* `InputMapContext` erstellt beim Registrieren eine eigene Array-Kopie der Map-Namen.
    
* Kontextauswahl verwendet einen Dictionary-Lookup über `InputContextHandle`.
    
* `SetContext()` überträgt lediglich die bereits gespeicherte Map-Namen-Liste an die Registry.
    
* Die eigentliche Map-Evaluation findet anschließend ausschließlich innerhalb der `InputRegistry` statt.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Alle Action Maps, die in einem Kontext referenziert werden, müssen bereits in der `InputRegistry` registriert sein.
    
* Ein `InputContextHandle` darf innerhalb des Managers nur einmal registriert werden.
    
* `SetContext()` kann nur einen zuvor registrierten Kontext auswählen.
    
* Die `InputRegistry` muss vor der Registrierung der Kontexte die benötigten Action Maps enthalten.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**:
      
    * `InputContext` verändert seine gespeicherten Referenzen nach der Erstellung nicht über die öffentliche API.
        
    * Die Aktivierung eines Kontextes verändert ausschließlich den Zustand der verbundenen Action Maps.
        
* **Garantie**: `InputContext.MapNames` gibt stets eine schreibgeschützte Sicht (`IReadOnlyList<string>`) der registrierten Maps zurück.
    
* **Garantie**: Der ausgewählte Kontext definiert die vollständige Menge der Action Maps, die an der Input-Auswertung teilnehmen dürfen.
    
* **Garantie**:
       
    * `CurrentContext` entspricht dem zuletzt erfolgreich über `SetContext()` ausgewählten Kontext.
         
    * Wird ein unbekannter Kontext ausgewählt, bleibt `CurrentContext` unverändert.
        

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Das Context System besitzt keinen eigenen Engine- oder Orchestrator-Cycle.

Es wird während der Initialisierung beziehungsweise Konfiguration des Input-Systems verwendet und anschließend zur Laufzeit über `SetContext()` umgeschaltet.

Der relevante Ablauf ist:

1. `CreateMap`
       
2. `RegisterContext`
       
3. `SetContext`
       
4. `InputRegistry.SetMapWhitelist`
       
5. `InputRegistry.Process`
       
6. `InputMaps.Evaluate`
       

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Der `InputMapContextManager` bestimmt, welche Action Maps im aktuellen Input-Kontext zugelassen sind.

Die eigentliche Frame-Verarbeitung wird anschließend von der `InputRegistry` durchgeführt.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn kein Kontext ausgewählt wird, besitzt die `InputRegistry` keine durch das Context System gesetzte Map-Whitelist.

Dadurch kann kein gewünschter Anwendungskontext über das Context System für die Input-Auswertung ausgewählt werden.

Die eigentliche Frame-Auswertung verbleibt jedoch weiterhin vollständig bei der `InputRegistry`.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den Datenfluss von der Kontextregistrierung bis zur Laufzeit-Evaluation.

```mermaid
graph TD
    InputMaps --> InputRegistry
    InputRegistry --> InputMapContextManager

    InputContextHandle .-> InputMapContextManager
    InputMapContextManager -->|RegisterContext| InputMapContext
    InputMapContext -->|speichert| MapNames

    InputContextHandle .->|SetContext| InputMapContextManager
    InputMapContextManager -->|liest| MapNames
    InputMapContextManager -->|setzt vollständige Whitelist| InputRegistry

    InputRegistry -->|Process| InputMaps
    InputMaps -->|Evaluate| InputAnalyzer
```

Der Context Manager bestimmt dabei ausschließlich die zulässige Map-Menge.

Die eigentliche Priorisierung und Evaluation verbleibt bei der `InputRegistry`.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    IInputContext .-> InputMapContextManager
    IInputMapContextService .-> InputMapContextManager
    IInputMapContext .-> InputMapContext

    InputContextHandle .-> InputMapContextManager

    InputMapContextManager -->|verwaltet| InputMapContext
    InputMapContextManager -->|setzt Whitelist| InputRegistry

    InputRegistry -->|enthält| InputMaps
    InputRegistry -->|evaluiert| InputAnalyzer
```

* **Interfaces**:
    
    * `IInputContext`
        
    * `IInputMapContext`
        
    * `IInputMapContextService`
        
* **Klassen**:
    
    * `InputMapContext`
        
    * `InputMapContextManager`
        
    * `InputRegistry`
        
    * `InputContextHandle`
        
    * `InputMaps`
        
    * `InputAnalyzer`
        

---
