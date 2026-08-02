---
Datum: 30.07.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputBinding]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputSubsystem]]"
Tags:
  - Documentation
  - Module
  - Input
---

# 📒 Input Context System

Das Input Context System verwaltet logische Zustände (z. B. Gameplay, UI, Menü) innerhalb des Input-Moduls der TKingEngine und steuert das additive Aktivieren sowie Deaktivieren von zugehörigen Action Maps.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input` / `Abstractions.Module.Input`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Module.Input.Context`, `TKingEngine.Abstractions.Module.Input.API`
        
    * **Implementierung**: `TKingEngine.Modules.Input.Context`
        

### ❓ Warum existiert diese Klasse?

Das Input Context System gruppiert Action-Map-Referenzen zu logischen Betriebszuständen (z. B. Gameplay, UI, Menü) und ermöglicht deren gemeinsame Aktivierung oder Deaktivierung.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `InputContext`: Interne Datenrepräsentation eines registrierten Kontextes. Enthält den Namen sowie die zugeordneten Action-Map-Referenzen.
        
    * `IInputContextService` – *Dienst-Schnittstelle zur High-Level-Verwaltung und Umschaltung von Kontexten.*
        
* **Klasseneigenschaften**:
    
    * `InputContext`: `internal sealed class`, implementiert `IInputContext`.
        
    * `InputContextManager`: Verantwortlicher Service zur Laufzeitsteuerung. Löst Kontextdefinitionen auf und delegiert Aktivierungsbefehle an Action Maps.
        
* **Abhängigkeiten**:
    
    * `InputContextManager` benötigt `InputRegistry` zur Auflösung und Steuerung der einzelnen Action Maps.
        
    * `InputContextManager` hält eine interne Zuordnung `Dictionary<InputContextHandle, InputContext>`.
        

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur trennt Kontextdefinitionen von der Laufzeitsteuerung. Ein Kontext beschreibt lediglich eine Gruppe zusammengehöriger Action Maps, während der Manager deren Aktivierung innerhalb des Input-Systems koordiniert.

* **Gründe für das Design:**
    
    * **Additivität:** Das System ist explizit additiv ausgelegt – das Aktivieren eines Kontextes deaktiviert andere Kontexte nicht automatisch.
        
    * **Entkopplung:** High-Level-Systeme interagieren ausschließlich über `IInputContextService` und Typ-Sicherheiten wie `InputContextHandle`, ohne direkt auf die interne Datenstruktur zugreifen zu müssen.
        

### ❓ Fehlerverhalten?

* Bei doppelter Registrierung eines bereits vorhandenen Kontextes (`RegisterContext`) wird eine Warnung protokolliert und die Registrierung übersprungen.
    
* Bei Zugriffen auf nicht registrierte Kontexte (`EnableContext`, `DisableContext`) wird eine Warnung protokolliert und die Ausführung abgebrochen.
    
* Falls eine im Kontext enthaltene Action Map in der `InputRegistry` nicht gefunden wird (`registry.GetMap(...) is null`), wird eine Warnung geloggt und mit der nächsten Map fortgefahren.
    
* Es werden keine Exceptions geworfen oder abgefangen; fehlerhafte Zustände werden über Warnmeldungen behandelt und abgefangen.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Der `InputContextManager` verwaltet eine Zuordnung von `InputContextHandle` zu `InputContext`-Instanzen. Bei Aufruf von `EnableContext` oder `DisableContext` wird der entsprechende `InputContext` gesucht. Anschließend iteriert der Manager über dessen hinterlegte `MapNames`, löst diese über die `InputRegistry` auf und ruft auf den gefundenen Maps `Enable()` bzw. `Disable()` auf. Der Manager besitzt keine eigene Input-State-Logik. Er dient als Vermittler zwischen Kontextdefinitionen und der `InputRegistry`.

### ❓ Welche Prozesse führt sie aus?

1. **RegisterContext:** Prüft, ob der `InputContextHandle` bereits existiert. Wenn nicht, wird eine neue `InputContext`-Instanz erzeugt und im Dictionary gespeichert.
    
2. **EnableContext:** Sucht den Kontext zum Handle, fragt die Action Maps über `registry.GetMap(name)` ab und aktiviert jede vorhandene Map mittels `map.Enable()`.
    
3. **DisableContext:** Sucht den Kontext zum Handle, fragt die Action Maps über `registry.GetMap(name)` ab und deaktiviert jede vorhandene Map mittels `map.Disable()`.
    
* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Orchestrierungsaufgaben für das Input-Subsystem aus, indem sie als Brücke zwischen High-Level-Zuständen und der `InputRegistry` dient.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Die Registrierung und Speicherung von Input-Kontexten.
        
    * Das synchrone Durchschalten von `Enable()`- und `Disable()`-Befehlen an die über die `InputRegistry` aufgelösten Action Maps.
        
    * `InputContext` stellt eine unveränderliche Beschreibung eines Kontextes bereit.
        
    * `InputContextManager` registriert Kontexte und koordiniert deren Aktivierung.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Das Erstellen, Verwalten oder Speichern der eigentlichen Action-Map-Instanzen (gehört zu `InputRegistry`).
        
    * Automatische oder exklusive Zustandsumschaltungen (Kontexte sind additiv und müssen explizit verwaltet werden).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `InputContextHandle handle` und `string[] mapNames` bei `RegisterContext`.
        
    * `InputContextHandle handle` bei `EnableContext` / `DisableContext`.
        
* **Output**:
    
    * `Name` (`string`) über `IInputContext`.
        
    * `MapNames` (`IReadOnlyList<string>`) über `IInputContext`.
        
* **Datenfluss**: Der Aufrufer übergibt einen `InputContextHandle` an den `InputContextManager`. Dieser liest die im zugewiesenen `InputContext` enthaltenen Map-Namen aus und ruft die entsprechenden Ziel-Maps in der `InputRegistry` auf, um deren Zustand zu verändern.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

Nicht im Quellcode dokumentiert.

### ❓ Hat es besondere Performance Regeln?

* `InputContext` speichert die übergebenen Action-Map-Namen konstruktorseitig in einer neuen `List<string>`.
    
* Kontextaktivierung erfolgt synchron.
    
* Jede enthaltene Action Map wird über die `InputRegistry` aufgelöst.
    
* Die Komplexität hängt von der Anzahl der referenzierten Action Maps ab.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Erfordert eine gültige Instanz von `InputRegistry` bei der Konstruktion des `InputContextManager`.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**:
      
    * `InputContext` verändert seine gespeicherten Referenzen nach der Erstellung nicht über die öffentliche API.
        
    * Die Aktivierung eines Kontextes verändert ausschließlich den Zustand der verbundenen Action Maps.
        
* **Garantie**: `InputContext.MapNames` gibt stets eine schreibgeschützte Sicht (`IReadOnlyList<string>`) der registrierten Maps zurück.
    

---

## 🩷 Cycle

Nicht relevant.

---

## 🐍 Pipeline

Nicht relevant.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    IInputContextService .-> InputContextManager
    IInputContext .-> InputContext
    
    InputContextManager -->|verwendet| InputRegistry
    InputContextManager -->|speichert| InputContext
    InputContextHandle .-> InputContextManager
```

- **Interfaces**:
    
    - `IInputContext`
        
    - `IInputContextService`
        
- **Klassen**:
    
    - `InputContext`
        
    - `InputContextManager`
        
    - `InputRegistry`
        
    - `InputContextHandle`
          

---
