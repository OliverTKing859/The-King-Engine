---
Datum: 28.07.2026
Aktualisiert: 05.08.2026
Siehe auch:
  - "[[ModuleLifecycle]]"
  - "[[ModuleRegistry & ServiceRegistry]]"
Tags:
  - Documentation
  - Composition
  - Context
  - Service
  - Module
  - TKE
---

# 🧩 Module-Context & Module-Services

> [!warning] Historischer Architekturstand
> Der folgende Text beschreibt das frühere Composition-Modell. `IModuleContext` und `ModuleRegistry` wurden wieder eingeführt und gehören jetzt nach Core. Modulzugriffe laufen über `IModuleContext`; `IServiceContext` ist ausschließlich für Engine-/Backend-Dienste. Maßgeblicher aktueller Überblick: [[Engine Module Lifecycle]].

Die Schnittstellen `IModuleContext` und `IServiceContext` sowie ihre Implementierungen `ModuleContext` und `ServiceContext` bilden den zentralen Read-Only Lookup-Layer der TKingEngine. Sie ermöglichen Systemen und Modulen einen typsicheren Zugriff auf bereits registrierte Engine-Module und Infrastruktur-Services, ohne Zugriff auf deren Registrierung, Erstellung oder Lebenszyklusverwaltung zu erhalten. Der Layer dient ausschließlich der Laufzeitauflösung bestehender Instanzen und besitzt keine eigene Erzeugungsverantwortung.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Namespace**:
    
    * **Grundverträge**:
        
        * `TKingEngine.Abstractions.Composition`
            
    * **Schnittstellen**:
        
        * `TKingEngine.Composition.Context`
            
        * `TKingEngine.Composition.Context.Services`
            
    * **Implementierungen**:
        
        * `TKingEngine.Composition.Context`
            
        * `TKingEngine.Composition.Context.Services`
            

### ❓ Warum existiert diese Klasse?

Diese Klassen existieren, um Systemen und Modulen einen **typsicheren, lesenden Zugriff** auf registrierte Engine-Module (`IModule`) und querschnittliche Infrastruktur-Services zu bieten, ohne die interne Erzeugungs- oder Registrierungslogik offenzulegen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IModuleContext` – _Vertrag für den typsicheren Lesezugriff auf Engine-Module._
        
    * `IServiceContext` – _Vertrag für den typsicheren Lesezugriff auf Infrastruktur-Services._
        
    * `IModule` – Grundlegende Modul-Schnittstelle aller Engine-Module (Typ-Constraint für `IModuleContext`).
        
    * `IService` – Marker-Schnittstelle aller registrierbaren Infrastruktur-Services (Typ-Constraint für `IServiceContext`).
        
* **Klasseneigenschaften**:
    
    * `ModuleContext`: `sealed` (Kann nicht vererbt werden).
        
    * `ServiceContext`: Nicht `sealed`.
        

#### **Schnittstellen-Dokumentationen**

##### `IModuleContext`

Bietet Methoden zum Abfragen, Prüfen und sicheren Auslesen von `IModule`-Instanzen über ihren Laufzeittyp.

##### `IServiceContext`

Bietet Methoden zum Abfragen, Prüfen und sicheren Auslesen registrierter Infrastruktur-Services (`IService`) über ihren Laufzeittyp.

##### `IService`

Marker-Schnittstelle für alle registrierbaren Infrastruktur-Services der Engine.

Sie besitzt bewusst keine Methoden oder Eigenschaften und dient ausschließlich als gemeinsamer Basistyp für den Composition-Layer. Dadurch können ServiceContext, ServiceRegistry und alle generischen Registrierungs- und Auflösungsmechanismen ausschließlich gültige Engine-Services akzeptieren.

Die Schnittstelle stellt sicher, dass beliebige Klassen nicht versehentlich als Engine-Service registriert werden können und bildet den gemeinsamen Vertrag zwischen `TKingEngine.Abstractions` und der Composition-Schicht.

### ❓ Warum wurde diese Architektur entschieden?

Der Lookup-Layer wurde entworfen, um Modul- und Service-Abfragen strikt von der Registrierungsphase zu trennen.

**Gründe für das Design:**

* **Kapselung:** Nach der Bootstrap-Phase erlaubt das System nur noch Lesezugriffe über die Schnittstellen.
    
* **Typsicherheit:** Nutzung C#-generischer Typ-Constraints verhindert Type-Casting-Fehler zur Laufzeit.
    
* **Performance:** Direktes Mapping über `Dictionary<Type, T>` ermöglicht $O(1)$ Zugriffszeiten.
    
* **Entkopplung:** Service-Konsumenten kennen nur die Schnittstellen `IModuleContext` und `IServiceContext`, nicht aber deren Konkretisierung oder den Registrierungsmechanismus.
    
* **Einheitliche Engine-Verträge:** Sowohl Module (`IModule`) als auch Infrastruktur-Services (`IService`) besitzen gemeinsame Basisschnittstellen innerhalb von `TKingEngine.Abstractions`. Dadurch können alle Composition-Komponenten generisch, typsicher und ohne Abhängigkeit zu konkreten Implementierungen arbeiten.
    

### ❓ Fehlerverhalten?

* Bei Aufruf von `Get<T>()` wird geprüft, ob der angeforderte Typ registriert ist.
    
* Ist der Typ nicht vorhanden, wird ein Fehler über `ILogger.Error()` protokolliert und eine `InvalidOperationException` geworfen.
    
* Die Methoden `TryGet<T>()` und `Has<T>()` werfen keine Exceptions bei fehlenden Registrierungen.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Sowohl `ModuleContext` als auch `ModuleServices` speichern interne Lookup-Tabellen mit registrierten Referenzen. Bei Aufruf von `Get<T>()`, `TryGet<T>()` oder `Has<T>()` wird der Laufzeittyp des generischen Typparameters (`typeof(T)`) als Schlüssel im Dictionary gesucht und die abgelegte Instanz zurückgegeben.

### ❓ Welche Prozesse führt sie aus?

1. **Has:** Prüft via `ContainsKey(typeof(T))`, ob der Typ enthalten ist.
    
2. **TryGet:** Bietet eine fehlerfreie Abfrage via `TryGetValue()`. Liefert `true` und die Instanz zurück, wenn gefunden; andernfalls `false` und `null`.
    
3. **Get:** Ruft intern `TryGetValue()` auf.
    
    * Wenn erfolgreich: Gibt das Objekt gecastet auf `T` zurück.
        
    * Wenn fehlgeschlagen: Schreibt einen Log-Eintrag via `logger.Error()` und wirft eine `InvalidOperationException`.
        

* **Was darf sie nicht tätigen?**: Sie darf keine neuen Module oder Services registrieren, erzeugen oder deren Lebenszyklus verwalten.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellt reine Abfragedienste für alle Subsysteme und Module der Engine bereit.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Bereitstellung des schnellen, typsicheren Lesezugriffs auf registrierte `IModule`- und `IService`-Instanzen.
        
    * Diagnose-Logging und Exception-Handling bei fehlerhaften/fehlenden Modul- oder Service-Aufrufen.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Registrierung und Erzeugung von Modulen oder Services (gehört dem Orchestrator/ServiceRegistry).
        
    * Validierung des internen Zustands der zurückgegebenen Module.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * Generic Type Argument `TModule` / `TService` beim Aufruf.
        
* **Output**:
    
    * Instanz des Typs `TModule` / `TService` bei `Get<T>()` und `TryGet<T>()`.
        
    * `bool` bei `TryGet<T>()` und `Has<T>()`.
        
* **Datenfluss**: Der Aufrufer fordert per C#-Typ eine Instanz an. Die Klasse löst diesen Typ über das intern befüllte Dictionary auf und gibt die Referenz an den Aufrufer zurück.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

* Zugriffe erfolgen in $O(1)$ Komplexität über `Dictionary<Type, T>`.
    
* Die aktuelle Implementierung erzeugt bei erfolgreichen Standardpfaden keine Heap-Allokationen.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Die Instanzen müssen vor der Laufzeitphase von der Engine instanziiert und mit den entsprechenden Modul- und Service-Instanzen befüllt worden sein.
    
* Jeder registrierte Infrastruktur-Service muss `IService` implementieren.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Unter der Voraussetzung, dass die Registry während der Abfrage nicht verändert wird, garantiert `Has<T>() == true`, dass `Get<T>()` erfolgreich auflösen kann.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* **Nicht relevant.** Die Klassen durchlaufen selbst keine aktiven Lifecycle-Phasen (z. B. `Tick`, `Render`), sondern dienen als passive Container während der gesamten Systemlaufzeit.
    

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den Datenfluss beim Lesezugriff auf Module und Services.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
graph TD
    Consumer[Engine System / Module] -->|1 Get<T> / TryGet<T>| Context[ModuleContext]
    Consumer -->|1 Get<T> / TryGet<T>| Services[ServiceContext]
    
    Context .->|implements| IContext[IModuleContext]
    Services .->|implements| IServices[IServiceContext]
    
    Context -->|2 Lookup via Type, IModule| DictM[Dictionary<Type, IModule>]
    Services -->|2 Lookup via Type, IService| DictS[Dictionary<Type, IService>]
    
    DictM -->|3 Return Instance| ModuleInst[IModule Instance]
    DictS -->|3 Return Instance| ServiceInst[Service Instance]
    
    Context -->|Error Logging| Logger[ILogger]
    Services -->|Error Logging| Logger
```

* **Interfaces**:
    
    * `IModuleContext`
        
    * `IServiceContext`
        
    * `IModule`
        
    * `IService`
        

---
