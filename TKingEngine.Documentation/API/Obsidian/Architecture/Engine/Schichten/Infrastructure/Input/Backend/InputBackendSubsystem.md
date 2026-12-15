---
Datum: 30.07.2026
Siehe auch:
  - "[[SNInputBackend]]"
  - "[[SNInputConverter]]"
  - "[[SNInputDevice]]"
Tags:
  - Documentation
  - Infrastructure
  - Input
  - Backend
  - Resolver
---

# 🛠️ Input-Backend Subsystem Architecture

> **Historischer Architekturstand:** Aktive Contracts und Implementierungen liegen unter `TKingEngine.Infrastructure/Input/Backend`. Root übergibt eine neutrale `InputSettings.Provider`-Auswahl; Silk.NET-Typen bleiben in Infrastructure.

Das Input-Backend Subsystem der `TKingEngine` stellt die zentrale Infrastruktur-Schnittstelle zur dynamischen Auflösung und Bereitstellung konkreter Hardware-Treiber-Backends (z. B. Silk.NET) auf Basis abstrakter Konfigurationseinstellungen bereit.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure` / `Abstractions`
    
* **Namespace**: 
    
    * **Schnittstellen**: 
        
        * `TKingEngine.Abstractions.Infrastructure.Input.Backend`
            
    * **Implementierung**: 
        
        * `TKingEngine.Infrastructure.Input.Backend`
            

---

### ❓ Warum existiert diese Klasse?

Das System kapselt sämtliche zur Backend-Erzeugung benötigten Laufzeitabhängigkeiten und ermöglicht dadurch die spätere Auflösung konkreter Input-Backends zur Laufzeit.

---

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IInputBackendResolver` – *Vertrag zur Auflösung konkreter Input-Backends anhand abstrakter Konfigurationen.*
        
    * `IInputBackendServices` – *Factory-Vertrag zur Erzeugung des Resolvers und Verpackung des Ausführungskontextes.*
        

* **Klasseneigenschaften**:
    
    * `InputBackendContext` – *`sealed` Datencontainer für native Fenster-Handles und Hardwarekonfigurationen.*
        
    * `InputBackendResolver` – *`sealed` Implementierung von `IInputBackendResolver`.*
        
    * `InputBackendServices` – *`sealed` Implementierung von `IInputBackendServices`.*
        

* **Typenbeziehungen**:
    
    * `InputBackendServices` instanziiert `InputBackendContext` und `InputBackendResolver`.
        
    * `InputBackendResolver` nutzt `InputBackendContext` und instanziiert anhand der bereitgestellten `InputBackendSettings` das passende konkrete Input-Backend.
        
    * `InputBackendContext` kapselt `IWindowInputContext` und `InputDeviceConfig`.
        

#### **Schnittstellen-Dokumentationen**

##### `IInputBackendResolver`

Prozedurale Schnittstelle zur Ermittlung und Erzeugung konkreter `IInputBackend`-Treiber.

```csharp
public interface IInputBackendResolver
{
    IInputBackend Resolve(InputBackendSettings settings);
}
````

##### `IInputBackendServices`

Factory-Schnittstelle für höhere Ebenen zur Erzeugung des `IInputBackendResolver`.

C#

```
public interface IInputBackendServices
{
    IInputBackendResolver CreateResolver(
        IWindowInputContext windowInputContext,
        InputDeviceConfig deviceConfig,
        ILogger logger
    );
}
```

### ❓ Warum wurde diese Architektur entschieden?

Die Trennung von Factory (`InputBackendServices`), Resolver (`InputBackendResolver`) und Context (`InputBackendContext`) garantiert ein sauberes Kompositions-Pattern im Infrastructure-Layer.

* **Kapselung & Sicherheit**: Die Anwendung/Module müssen sich nicht um die manuelle Zusammenstellung des Kontextes oder Treiber-Mapping kümmern.
    
* **Erweiterbarkeit**: Neue Treiber (z. B. SDL) können durch Hinzufügen weiterer Typ-Fälle im Resolver integriert werden. Der Resolver muss dafür um einen weiteren Mapping-Fall erweitert werden.
    
* **Deferred Handling**: Da native Windowing-Subsysteme beim Erststart eventuell noch nicht vollständig gebunden sind, wird der Zugriff über den verpackten Kontext verzögert bereitgestellt.
    

### ❓ Fehlerverhalten?

* **Exceptions**: `InputBackendResolver.Resolve` wirft eine `NotSupportedException`, wenn für den übergebenen `InputBackendSettings`-Typ kein passendes Backend im Resolver registriert ist.
    
* **Behandlung**: Der Fehler wird vor dem Wurf intern in das Log-System geschrieben und direkt an den Aufrufer weitergegeben.
    

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

1. `InputBackendServices.CreateResolver` nimmt native Kontext-Größen (`IWindowInputContext`, `InputDeviceConfig`) entgegen, bündelt diese im `InputBackendContext` und instanziiert den `InputBackendResolver`.
    
2. Der `InputBackendResolver` bestimmt anhand des Laufzeittyps der übergebenen `InputBackendSettings` mittels C# Pattern Matching die passende Backend-Implementierung.
    
3. Bei Übereinstimmung (z. B. `SilkNetInputSettings`) wird die entsprechende Implementierung (z. B. `SilkNetInputBackend`) mit dem erzeugten Kontext instanziiert.
    

### ❓ Welche Prozesse führt sie aus?

1. **Kontext-Kapselung**: Zusammenführung von nativem Fenster-Kontext und Hardware-Konfigurationsparametern.
    
2. **Backend-Auflösung**: Auswertung des Laufzeittyps von `InputBackendSettings` und Erzeugung des konkreten Treibers.
    
3. **Fehlerdiagnose**: Diagnoseprotokollierung: Erfolgreiche Backend-Auflösungen sowie Fehlerfälle werden protokolliert.
    

* **Was darf sie nicht tätigen?**: Sie verarbeitet selbst keine physischen Hardware-Eingaben (Keyboards, Mäuse) und verwaltet keinen Fenster-Lifecycle.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellt reine Infrastruktur- und Erzeugungsdienste für die übergeordneten Eingabesysteme bereit.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Sichere Verpackung der Laufzeit-Abhängigkeiten in einen Kontext.
        
    * Dynamische Zuweisung und Instanziierung des passenden Input-Treiber-Backends.
        
    * Fehlerbehandlung und Fehler-Logging bei nicht unterstützten Settings.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Konkrete Input-Polling- oder Event-Verarbeitungslogik der Hardware.
        
    * Erzeugung oder Steuerung des zugrundeliegenden Fenstersystems (`IWindowInputContext`).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `IWindowInputContext`, `InputDeviceConfig` über `InputBackendServices.CreateResolver`.
        
    * `InputBackendSettings` über `IInputBackendResolver.Resolve`.
        
* **Output**:
    
    * `IInputBackendResolver` (aus Factory).
        
    * `IInputBackend` (aus Resolver).
        
* **Datenfluss**: Die Eingabeparameter werden einmalig im `InputBackendContext` gespeichert und anschließend vom Resolver verwendet, um anhand der übergebenen Backend-Einstellungen eine passende Backend-Implementierung zu erzeugen.
    

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Nicht thread-safe. Die Instanziierung und Auflösung erfolgt sequentiell im Initialisierungskreislauf der Engine.
    

### ❓ Hat es besondere Performance Regeln?

Nicht relevant. Die Instanziierung und Auflösung erfolgt ausschließlich beim Subsystem-Setup.

### ❓ Gibt es bestimmte Vorraussetzungen?

* Gültige Instanzen von `IWindowInputContext` und `InputDeviceConfig` müssen der Factory übergeben werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: `Resolve` liefert bei unterstützten `InputBackendSettings` eine gültige `IInputBackend`-Implementierung zurück oder beendet den Vorgang deterministisch mit einer `NotSupportedException`.
    

## 🩷 Cycle

Nicht relevant. Die Klassen nehmen nicht direkt an den wiederkehrenden Orchestrator- oder Tick-Cycles teil, sondern dienen ausschließlich als Infrastruktur-Bausteine während der Initialisierungs- und Setup-Phasen.

## 🐍 Pipeline

Nicht relevant.

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
classDiagram
    
    class InputBackendServices
    class IInputBackendServices {
        <<interface>>
    }
    
    class InputBackendResolver
    class IInputBackendResolver {
        <<interface>>
    }
    
    class InputBackendContext
    class IWindowInputContext {
        <<interface>>
    }
    
    class InputDeviceConfig
    
    class InputBackendSettings
    
    class SilkNetInputBackend
    class IInputBackend {
        <<interface>>
    }
    
    InputBackendServices ..|> IInputBackendServices
    InputBackendResolver ..|> IInputBackendResolver
    SilkNetInputBackend ..|> IInputBackend
    
    InputBackendServices --> InputBackendContext : erzeugt
    InputBackendServices --> InputBackendResolver : instanziiert
    
    InputBackendContext --> IWindowInputContext : kapselt
    InputBackendContext --> InputDeviceConfig : kapselt
    
    InputBackendResolver --> InputBackendContext : verwendet
    InputBackendResolver --> InputBackendSettings : wertet aus
    InputBackendResolver --> SilkNetInputBackend : instanziiert
```

* **Interfaces**:
    
    * `IInputBackendServices`
        
    * `IInputBackendResolver`
        
    * `IInputBackend`
        
    * `IWindowInputContext`
        
* **Klassen & Data Handling**:
    
    * `InputBackendServices`
        
    * `InputBackendResolver`
        
    * `InputBackendContext`
        
    * `InputBackendSettings` / `SilkNetInputSettings`
        
    * `InputDeviceConfig`
          

---
