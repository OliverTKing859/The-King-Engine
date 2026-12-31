---
Datum: 28.07.2026
Siehe auch:
  - "[[ModuleLifecycle]]"
  - "[[ModuleContext & ModuleService]]"
Tags:
  - Documentation
  - Composition
  - Module
  - Registry
  - Service
  - TKE
---

# 🧺 Module-Registry & Service-Registry

> [!warning] Historischer Architekturstand
> Diese Beschreibung entspricht nicht mehr der aktuellen Trennung. `IModuleRegistry`/`ModuleRegistry` und `IModuleContext`/`ModuleContext` liegen im Core und verwalten Modulinstanzen bzw. Modulverträge. `IServiceRegistry`/`IServiceContext` bleiben ebenfalls im Core, sind aber für Engine- und Backend-Dienste reserviert. Aktueller Überblick: [[Engine Module Lifecycle]].

Die Schnittstellen `IModuleRegistry` und `IServiceRegistry` sowie deren Implementierungen `ModuleRegistry` und `ServiceRegistry` bilden den Write-Only-Registrierungslayer der TKingEngine. Sie dienen während der Bootstrap- und Kompositionsphase als getrennte Wege zur Registrierung von Modulen und Backend-Diensten.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Composition`
     
* **Namespace**:
    
    * **Schnittstellen**: `TKingEngine.Composition.Registry.Module`, `TKingEngine.Composition.Registry.Services`
        
    * **Implementierungen**: `TKingEngine.Composition.Registry.Module`, `TKingEngine.Composition.Registry.Services`
        

### ❓ Warum existiert diese Klasse?

Diese Klassen existieren, um das **Interface Segregation Principle (ISP)** und die Trennung von Lese- und Schreiboperationen **Command Query Separation (CQS)** durchzusetzen. Sie stellen sicher, dass das Registrieren von Modulen und Services auf die Bootstrap-Phase beschränkt bleibt und Komponenten zur Laufzeit keinen schreibenden Zugriff auf die Container erhalten.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IModuleRegistry` – *Schreibvertrag für die Registrierung von `IModule`-Instanzen.*
        
    * `IServiceRegistry` – *Schreibvertrag für die Registrierung von Infrastruktur-Services.*
        
    * `IModule` – *Typ-Constraint für zu registrierende Module.*
        
* **Klasseneigenschaften**:
    
    * `ModuleRegistry`: Nicht `sealed`.
        
    * `ServiceRegistry`: Nicht `sealed`.
        

#### **Schnittstellen-Dokumentationen**

##### `IModuleRegistry`

Definiert die Methode `Register<TModule>()`, um Modulinstanzen während des Engine-Starts im zentralen Modul-Container zu hinterlegen.

##### `IServiceRegistry`

Definiert die Methode `Register<TService>()`, um universelle Service-Instanzen im Service-Container der Engine zu hinterlegen.

### ❓ Warum wurde diese Architektur entschieden?

Die Trennung zwischen Registrierung (`Registry`) und Abfrage (`Context` / `Services`) wurde gewählt, um die Systemarchitektur während der Ausführung stabil zu halten.

**Gründe für das Design:**

* **Command-Query-Segregation:** Module und Subsysteme erhalten zur Laufzeit nur die Read-Only-Interfaces (`IModuleContext`, `IModuleServices`), wodurch ein unbeabsichtigtes Überschreiben von Services oder Modulen verhindert wird.
    
* **Kapselung:** Der Registrierungsmechanismus kapselt den direkten Zugriff auf die internen Dictionaries der Context-Klassen.
    
* **Deterministischer Lifecycle:** Die Registrierung erfolgt strikt während der Startphase vor der Ausführung anderer Lifecycle-Phasen.
    

### ❓ Fehlerverhalten?

* Im bereitgestellten Quellcode ist keine explizite Fehlerbehandlung (z. B. `try-catch` oder Null-Checks) enthalten.
    
* Bei der Registrierung wird der Indexer (`[typeof(T)] = instance`) verwendet. Bereits vorhandene Typ-Registrierungen werden ohne Fehlermeldung oder Ausnahme überschrieben.
    
* Mehrfache Registrierungen desselben Typs überschreiben den vorherigen Eintrag ohne Warnung oder Ausnahme.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`ModuleRegistry` hält eine Referenz auf die konkrete `ModuleContext`-Instanz, `ServiceRegistry` auf die `ServiceContext`-Instanz. Bei Aufruf von `Register<T>()` wird der jeweilige Typ (`typeof(T)`) als Schlüssel im Dictionary des Ziel-Contexts hinterlegt und der Instanzwert zugewiesen. Delegiert den Schreibvorgang an das interne Dictionary des Zielkontexts.

### ❓ Welche Prozesse führt sie aus?

1. **Register:** Nimmt eine Modul- oder Service-Instanz entgegen.
    
2. **Assign:** Schreibt die Instanz mit dem Schlüssel `typeof(T)` direkt in das interne `Modules`- bzw. `Services`-Dictionary der zugrunde liegenden Context-Klasse.
    
* **Was darf sie nicht tätigen?**: Sie darf keine Abfragen durchführen, keine Objekte löschen und den Lebenszyklus der registrierten Komponenten nicht starten oder verwalten.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Registrierungsaufgaben für das Gesamtsystem und den Engine-Orchestrator aus, um den Context zu befüllen.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Das Entgegennehmen von Modul- und Service-Instanzen während der Bootstrap-Phase.
        
    * Befüllung der zugrunde liegenden Laufzeit-Registries (`ModuleContext` / `ModuleServices`).
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Das Auflösen oder Abfragen von Instanzen (Aufgabe von `IModuleContext` / `IModuleServices`).
        
    * Die Prüfung von Modulabhängigkeiten oder Validierung der Ausführungsreihenfolge.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * Instanz `module` (vom Typ `TModule`) bzw. `instance` (vom Typ `TService`).
        
* **Output**:
    
    * Keine Rückgabewerte (`void`).
        
* **Datenfluss**: Instanzen fließen während der Initialisierung über die `Register()`-Methoden in die Registries hinein und werden direkt in die Dictionaries der verbundenen Context-Klassen weitergeleitet.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

* Die Registrierung erfolgt mit $O(1)$ Komplexität über Dictionary-Schreibzugriffe.
    
* Es finden bei der Registrierung keine zusätzlichen Speicherallokationen statt, außer dem internen Rehash des Dictionaries bei Kapazitätserweiterung.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Gültige Instanzen von `ModuleContext` bzw. `ServiceContext` müssen den Konstruktoren bei der Instanziierung übergeben werden.
    
* Registrierungen müssen abgeschlossen sein, bevor der Lesezugriff auf die Context-Klassen freigegeben wird.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Invariante**: Ein Schreibzugriff über `Register<T>()` platziert das Element direkt im Context, sodass ein anschließendes `Has<T>()` im Context sofort `true` ergibt. Nach erfolgreicher Registrierung kann die entsprechende Lookup-Schnittstelle den Typ unmittelbar auflösen.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* **Nicht relevant.** Die Registry-Klassen verbleiben nach der Bootstrap-Phase passiv und durchlaufen keine aktiven Lifecycle-Phasen.
    

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den Datenfluss während der Registrierungsphase beim Systemstart.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Bootstrap[Orchestrator / Bootstrap] -->|1 Register<T>| ModReg[ModuleRegistry]
    Bootstrap -->|1 Register<T>| SvcReg[ServiceRegistry]
    
    ModReg .->|implements| IModReg[IModuleRegistry]
    SvcReg .->|implements| ISvcReg[IServiceRegistry]
    
    ModReg -->|2 Writes into| ModCtx[ModuleContext]
    SvcReg -->|2 Writes into| SvcCtx[ServiceContext]
    
    ModCtx -->|Internal Dictionary| DictM[Dictionary<Type, IModule>]
    SvcCtx -->|Internal Dictionary| DictS[Dictionary<Type, object>]

```

* **Interfaces**:
    
    * `IModuleRegistry`
        
    * `IServiceRegistry`
        
    * `IModule`
        
* **Context-Klassen**:
    
    * `ModuleContext`
        
    * `ServiceContext`
        

---
