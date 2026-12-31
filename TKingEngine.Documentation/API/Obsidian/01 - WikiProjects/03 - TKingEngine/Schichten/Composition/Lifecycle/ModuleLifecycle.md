---
Datum: 27.07.2026
Siehe auch:
  - "[[ModuleContext & ModuleService]]"
  - "[[ModuleRegistry & ServiceRegistry]]"
Tags: 
  - Documentation 
  - Composition
  - Lifecycle
  - Cycle
  - Module
  - TKE
---


# 🩷 Modul-Lebenszyklus (Composition Lifecycle Interfaces)

> [!warning] Historischer Architekturstand
> Die Lifecycle-Interfaces liegen jetzt in `TKingEngine.Core.Module.Lifecycle`. `Configure()` ist parameterlos; `Wire` erhält `IModuleContext` und `IServiceContext` getrennt. Maßgeblicher aktueller Vertrag und Ablauf: [[Engine Module Lifecycle]].

Die Interfaces definieren die grundlegenden Verträge für das **phasenbasierte Lifecycle-Modell** aller Module innerhalb der TKingEngine. Sie regeln den deterministischen Lebenszyklus von der ersten Instanziierung über die Konfiguration, Verdrahtung und Validierung bis hin zur Ausführung und Ressourcenbereinigung.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Composition`
    
* **Namespace**: `TKingEngine.Composition.Lifecycle`
    
    * **Schnittstelle**: `IModule`, `IBuildableModule`, `IConfigurableModule`, `IWireableModule`, `IValidatableModule`, `IActivatableModule`, `IRuntimeableModule`, `IDisposableModule`
        
    * **Implementierung**: Nicht zutreffend (Schnittstellendefinitionen)
        

### ❓ Warum existiert diese Klasse?

Die Interfaces existieren, um ein hochgradig modulares, entkoppeltes und phasenbasiertes Initialisierungsmodell durchzusetzen. Anstatt dass Module unkontrolliert bei ihrer Instanziierung Ressourcen allokieren oder Abhängigkeiten auflösen, erzwingen diese Verträge eine schrittweise, deterministische Ausführung durch den `EngineOrchestrator`.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IModule` – *Basisvertrag für alle Lebenszyklus-gesteuerten Module; liefert die Modul-Identität (`Name`).*
        
    * `IBuildableModule` – *Phase 1: Erstellt interne Strukturen und allokiert eigene Kernressourcen.*
        
    * `IConfigurableModule` – *Phase 2: Lädt und wendet Konfigurationen sowie Laufzeitparameter an.*
        
    * `IWireableModule` – *Phase 3: Verdrahtet Modulabhängigkeiten über `IModuleContext` und `IModuleServices`.*
        
    * `IValidatableModule` – *Phase 4: Validiert den internen Status und prüft die Integrität gebundener Abhängigkeiten.*
        
    * `IActivatableModule` – *Phase 5: Aktiviert betriebsbereite Komponenten nach Bereitstellung harter Subsysteme (z. B. Window/GPU).*
        
    * `IRuntimeableModule` – *Phase 6: Registriert Ausführungssysteme im zentralen `IRuntimeRegistry`.*
        
    * `IDisposableModule` – *Phase 7: Führt die deterministische Ressourcenbereinigung bei Systemabschluss durch.*
        
* **Klasseneigenschaften**:
    
    * Interfaces (Schnittstellen).
* **Direkte Beziehungen**:
    
* `IModuleContext` & `IModuleServices` – *Werden in `IWireableModule.Wire(...)` zur Abhängigkeitsauflösung übergeben.*
        
* `IRuntimeRegistry` – *Wird in `IRuntimeableModule.Runtime(...)` zur Registrierung von Systemen übergeben.*
        

### ❓ Warum wurde diese Architektur entschieden?

Die Aufteilung des Modul-Lebenszyklus in granulare Phase-Interfaces ermöglicht feingliedrige Kontrolle und maximale Flexibilität. Ein Modul muss nur die Phasen implementieren, die es tatsächlich benötigt.

**Gründe für das Design:**
    
* **Vermeidung von zirkulären Abhängigkeiten:** Durch die getrennten Phasen (erst Bauen, dann Konfigurieren, dann Verdrahten) wird sichergestellt, dass Abhängigkeiten erst aufgelöst werden, wenn alle Module existieren.
        
* **Hohe Erweiterbarkeit:** Neue Engine-Module fügen sich nahtlos in den bestehenden Orchestrator-Ablauf ein, ohne dass Kernroutinen geändert werden müssen.
        
* **Sicherheit:** Phase 5 (`IActivatableModule`) und Phase 6 (`IRuntimeableModule`) trennen die hardware- und laufzeitgebundene Aktivierung explizit von der Registrierung der Ausführungsschleifen.
        

### ❓ Fehlerverhalten?

* `IValidatableModule.Validate()`: Wirft explizit eine Exception (`System.Exception`), wenn die interne Validierung fehlschlägt oder erforderliche Abhängigkeiten fehlen.
    
* Für die übrigen Schnittstellen ist im Code kein spezifisches Fehlerverhalten definiert; auftretende Exceptions werden an den Orchestration-Aufrufer weitergegeben.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Jedes Interface definiert exakt eine Methode, die einer spezifischen Phase des `EngineOrchestrator`-Durchlaufs entspricht. Die Module implementieren eine oder mehrere dieser Schnittstellen. Der Orchestrator prüft beim Phasen-Durchlauf die Modulinstanzen typbasiert auf Vorhandensein dieser Interfaces und ruft die Methoden sequentiell auf.

### ❓ Welche Prozesse führt sie aus?

1. **Identity (`IModule`):** Stellt den eindeutigen Modulnamen (`Name`) bereit.
    
2. **Build (`IBuildableModule`):** Allokiert interne Datenstrukturen und bereitet eigene Ressourcen ohne externe Abhängigkeiten vor.
    
3. **Config (`IConfigurableModule`):** Liest Laufzeiteinstellungen und externe Parameter ein.
    
4. **Wire (`IWireableModule`):** Verbindet das Modul mit `IModuleContext` und `IModuleServices`.
    
5. **Validate (`IValidatableModule`):** Prüft den Modulzustand auf Vollständigkeit und Konsistenz.
    
6. **Activate (`IActivatableModule`):** Schaltet native Geräte und runtime-gebundene Ressourcen frei.
    
7. **Runtime (`IRuntimeableModule`):** Trägt Ausführungssysteme in das bereitgestellte `IRuntimeRegistry` ein.
    
8. **Dispose (`IDisposableModule`):** Gibt native Handles, Unmanaged Memory und Treiber-Allokationen frei.
    
* **Was darf sie nicht tätigen?**:
    
    * `IBuildableModule`: Darf in Phase 1 noch auf keine externen Abhängigkeiten zugreifen.
        
    * `IActivatableModule`: Darf in Phase 5 explizit **keine** Registrierungen im Engine-Loop vornehmen (dafür ist `IRuntimeableModule` vorgesehen).
        
    * `IDisposableModule`: Darf **keine** Geschwistermodule oder gemeinsam genutzte externe Abhängigkeiten manuell entsorgen (Disposal erfolgt ausschließlich über den Orchestrator in umgekehrter Registrierungsreihenfolge).
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Die Schnittstellen definieren Verträge, die von Modulen implementiert werden, um Aufgaben für den `EngineOrchestrator` und das Gesamtsystem bereitzustellen.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Bereitstellung klar getrennter Verträge für jede einzelne Phase der Engine-Initialisierung und -Entsorgung.
        
    * Gewährleistung von Typen-Sicherheit und einheitlichen Verträgen für die Engine-Komposition.
        

* **Ausdrücklich nicht verantwortlich für**:
    
    * Die Ausführung oder Steuerung der Phasen-Reihenfolge (obliegt dem `EngineOrchestrator`).
        
    * Die konkrete Logik der Modulimplementierungen.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `IWireableModule.Wire`: `IModuleContext context`, `IModuleServices services`.
        
    * `IRuntimeableModule.Runtime`: `IRuntimeRegistry registry`.
        
* **Output**:
    
    * `IModule.Name`: Gibt den Modulnamen als `string` zurück.
        
* **Datenfluss**: Der Orchestrator reicht die benötigten Infrastruktur-Objekte (`Context`, `Services`, `Registry`) beim jeweiligen Phasenaufruf in die Methoden der Module hinein.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

* Nicht relevant (Schnittstellendefinitionen).
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* `IWireableModule.Wire` setzt gültige Instanzen von `IModuleContext` und `IModuleServices` voraus.
    
* `IRuntimeableModule.Runtime` setzt eine gültige Instanz von `IRuntimeRegistry` voraus.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Die Entsorgung via `IDisposableModule` wird vom Orchestrator stets in **umgekehrter Registrierungsreihenfolge** (Reverse Order) ausgeführt.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Schnittstellen decken direkt die einzelnen Phasen des **Orchestrator-Cycles** ab:

1. **Identity**: `IModule`
    
2. **Build**: `IBuildableModule` (Phase 1)
    
3. **Config**: `IConfigurableModule` (Phase 2)
    
4. **Wire**: `IWireableModule` (Phase 3)
    
5. **Validate**: `IValidatableModule` (Phase 4)
    
6. **Activate**: `IActivatableModule` (Phase 5)
    
7. **Runtime**: `IRuntimeableModule` (Phase 6)
    
8. **Dispose**: `IDisposableModule` (Phase 7 - in umgekehrter Reihenfolge)
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie definieren die vertragliche Schnittstelle, die der Orchestrator abfragt und ausführt.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn ein Modul die entsprechenden Schnittstellen nicht implementiert, nimmt es an den jeweiligen Lebenszyklusphasen des Orchestrators nicht teil.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

[IModule] ➔ IBuildableModule ➔ IConfigurableModule ➔ IWireableModule ➔ IValidatableModule ➔ IActivatableModule ➔ IRuntimeableModule ➔ IDisposableModule (Reverse)

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    subgraph Base
        IMod[IModule]
    end

    subgraph Pre-Runtime Lifecycle
        IMod .-> IBuild[IBuildableModule]
        IMod .-> IConf[IConfigurableModule]
        IMod .-> IWire[IWireableModule]
        IMod .-> IVal[IValidatableModule]
    end

    subgraph Runtime & Teardown Lifecycle
        IMod .-> IAct[IActivatableModule]
        IMod .-> IRun[IRuntimeableModule]
        IMod .-> IDisp[IDisposableModule]
    end

    IWire -->|uses| Ctx[IModuleContext]
    IWire -->|uses| Svc[IModuleServices]
    IRun -->|uses| Reg[IRuntimeRegistry]

```

* **Interfaces**:
    
    * `IModule`
        
    * `IBuildableModule`
        
    * `IConfigurableModule`
        
    * `IWireableModule`
        
    * `IValidatableModule`
        
    * `IActivatableModule`
        
    * `IRuntimeableModule`
        
    * `IDisposableModule`
        

* **Infrastruktur & Kontexte**:
    * `IModuleContext`
        
    * `IModuleServices`
        
    * `IRuntimeRegistry`
        

---
