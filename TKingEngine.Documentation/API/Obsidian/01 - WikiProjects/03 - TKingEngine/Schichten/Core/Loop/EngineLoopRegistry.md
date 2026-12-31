---
Datum: 26.07.2026
Aktualisiert: 28.07.2026
  - "[[EngineLoop]]"
  - "[[EngineLifecycle]]"
  - "[[RuntimeRegistry]]"
tags:
  - Core
  - Documentation
  - Engine
  - Loop
  - TKE
---

# 🧱 Engine-Loop-Registry & 🤝 I-Engine-Loop-Registry

Die Schnittstelle `IEngineLoopRegistry` und deren konkrete Implementierung `EngineLoopRegistry` bilden die Registrierungs- und Weiterleitungsschicht (Forwarding Layer) für Subsysteme und Komponenten in das interne Lifecycle-Tick-System der Engine.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

- **Engine Layer**: `Abstractions` / `Core`
    
- **Namespace**:
    
    - Schnittstelle: `TKingEngine.Abstractions.Core.Loop`
    
    - Implementierung: `TKingEngine.Core.Loop`
    

### ❓ Warum existiert diese Klasse?

Die Schnittstelle und Klasse existieren als entkoppelter Registrierungsvertrag und API-Wrapper. Sie ermöglichen es Modulen, Systemen und Komponenten, sich für bestimmte Ausführungsphasen (Initialisierung, PreTick, Fixed-Tick, PostTick, Rendering, Disposal) zu registrieren, ohne direkten Zugriff auf den internen Registry-Manager (`EngineLifecycle`) gewähren zu müssen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

- **Verträge / Schnittstellen**:
    
    - `IEngineLoopRegistry` – *Öffentlicher Vertrag für die Registrierung von Subsystemen in den Ausführungsphasen.*
        
    - `IInitializable` – *Vertrag für einmalige Startup-Initialisierung.*
        
    - `IPreTickable` – *Vertrag für frühe Frame-Vorbereitungsphasen.*
        
    - `ITickable` – *Vertrag für variable Frame-basierte Runtime-Updates.*
        
    - `IFixedTickable` – *Vertrag für deterministische Fixed-Step-Simulationen.*
        
    - `IPostTickable` – *Vertrag für späte Frame-Bereinigungsphasen.*
        
    - `IRenderable` – *Vertrag für visuelle Interpolations- und Zeichenaufrufe.*
        
    - `IDisposable` – *Standard-Vertrag für Ressourcenbereinigung beim Herunterfahren.*
        
- **Abhängigkeiten / Feld-Komponenten**:
    
    - `EngineLifecycle` – *Interner Lifecycle-Manager, an den alle Registrierungsaufrufe weitergeleitet werden.*
        
- **Klasseneigenschaften**:
    
    - `sealed` (Kann nicht vererbt werden).
        

### ❓ Warum wurde diese Architektur entschieden?

Die Einführung der `IEngineLoopRegistry`-Schnittstelle kapselt die interne Implementierung von `EngineLifecycle`. Module erhalten während der Aktivierungsphase lediglich die Abstraktion des Builders. Dadurch wird verhindert, dass externe Systeme direkt auf Ausführungsmethoden wie `TickUpdate` oder `InitializeAll` von `EngineLifecycle` zugreifen können.

- **Alternativen (Entscheidung)**: Der direkte Zugriff aller Module auf `EngineLifecycle` wurde verworfen, um unerwünschte manuelle Lifecycle-Aufrufe durch Drittkomponenten auszuschließen.
    

### ❓ Fehlerverhalten?

Im bereitgestellten Quellcode ist keine explizite Fehlerbehandlung (z. B. `try-catch` oder Null-Checks) enthalten. Werden `null`-Referenzen an die Registrierungsmethoden übergeben, hängt das genaue Verhalten von den Absicherungen in `EngineLifecycle` ab bzw. es wird an den Aufrufer weitergegeben.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`EngineLoopRegistry` nimmt im Konstruktor eine Referenz auf das `EngineLifecycle`-Objekt entgegen. Bei jedem Aufruf einer Registrierungsmethode (`RegisterInitializable`, `RegisterPreUpdate`, `RegisterUpdate`, `RegisterFixedUpdate`, `RegisterPostUpdate`, `RegisterRenderable`, `RegisterDisposable`) leitet die Klasse das Zielobjekt (`target`) direkt an die entsprechende Registrierungsmethode von `EngineLifecycle` weiter.

### ❓ Welche Prozesse führt sie aus?

1. **RegisterInitializable(IInitializable target)**: Leitet an `engineLifecycle.Register(target)` weiter.
    
2. **RegisterPreUpdate(IPreTickable target)**: Leitet an `engineLifecycle.RegisterPreUpdate(target)` weiter.
    
3. **RegisterUpdate(ITickable target)**: Leitet an `engineLifecycle.RegisterUpdate(target)` weiter. Diese Phase wird einmal pro Frame ausgeführt und dient für variable Laufzeitlogik.
    
4. **RegisterFixedUpdate(IFixedTickable target)**: Leitet an `engineLifecycle.RegisterFixedUpdate(target)` weiter. Diese Phase wird mit einem konstanten Zeitschritt ausgeführt und dient für deterministische Simulationen.
    
5. **RegisterPostUpdate(IPostTickable target)**: Leitet an `engineLifecycle.RegisterPostUpdate(target)` weiter.
    
6. **RegisterRenderable(IRenderable target)**: Leitet an `engineLifecycle.RegisterRender(target)` weiter.
    
7. **RegisterDisposable(IDisposable target)**: Leitet an `engineLifecycle.Register(target)` weiter.
    
- **Was darf sie nicht tätigen?**: Sie darf Ausführungsphasen (wie Ticks, Rendering oder Disposing) nicht selbst auslösen oder steuern.
    
- **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt reine Weiterleitungs- und Kapselungsaufgaben im Auftrag von `EngineLifecycle` und den registrierenden Modulen aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

- **Verantwortlich für**:
    
    - Bereitstellung einer sauberen Schnittstelle (`IEngineLoopRegistry`) zur Systemregistrierung.
        
    - Exakte 1:1-Weiterleitung von Registrierungsanfragen an die zugrunde liegende `EngineLifecycle`-Instanz.
        
- **Ausdrücklich nicht verantwortlich für**:
    
    - Verwaltung der internen Listen oder Kollektionen registrierter Komponenten (Verantwortung von `EngineLifecycle`).
        
    - Ausführung oder zeitliche Steuerung der Ticks/Lifecycle-Phasen (Verantwortung von `EngineLoop` und `EngineLifecycle`).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

- **Input**:
    
    - Instanzen von Schnittstellen:
        - `IInitializable`,
            
        - `IPreTickable`,
            
        - `ITickable`,
            
        - `IFixedTickable`,
            
        - `IPostTickable`,
            
        - `IRenderable`,
            
        - `IDisposable`.
            
- **Output**:
    
    - Keine direkten Rückgabewerte (`void`).
        
- **Datenfluss**: Instanzen fließen über die Methoden von `IEngineLoopRegistry` hinein und werden an `EngineLifecycle` durchgereicht.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

- Die Methoden sind reine Pass-Through-Delegationen (Forwarding), wodurch nahezu keine zusätzlichen Speicherallokationen oder Laufzeit-Overheads entstehen.
    
- Die Methoden bestehen ausschließlich aus einer direkten Delegation und verursachen praktisch keinen zusätzlichen Laufzeitaufwand.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

- Zur Instanziierung von `EngineLoopRegistry` ist eine gültige, nicht-null Instanz von `EngineLifecycle` erforderlich.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

- **Kapselungsgarantie**: Externe Module erhalten über `IEngineLoopBuilder` ausschließlich Zugriff auf Registrierungsmethoden, nicht jedoch auf Steuerungs- oder Ausführungsmethoden von `EngineLifecycle`.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

`EngineLoopBuilder` nimmt selbst nicht an den fortlaufenden Frame-Cycles teil, ordnet jedoch andere Komponenten den entsprechenden Phasen zu:

1. **Initialization**: `RegisterInitializable`
    
2. **PreTick**: `RegisterPreUpdate`
    
3. **Tick**: `RegisterUpdate`
    
4. **FixedTick**: `RegisterFixedUpdate`
    
5. **PostTick**: `RegisterPostUpdate`
    
6. **Render**: `RegisterRenderable`
    
7. **Dispose**: `RegisterDisposable`
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie fungiert als Registrierungstor vor oder während der Aktivierungsphase der Engine, um Komponenten den jeweiligen Ausführungsphasen zuzuordnen.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Werden Komponenten nicht über den Builder registriert, verbleiben diese unberücksichtigt in den Lifecycle-Durchläufen von `EngineLifecycle` und werden bei Frame-Ticks oder Shutdown-Ereignissen nicht aufgerufen.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

```
[Module / System] ➔ IEngineLoopRegistry (EngineLoopRegistry) ➔ EngineLifecycle (Internal Registry)
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Module[Engine Module / System] -->|ruft Registrierung auf| BuilderInterface[IEngineLoopBuilder]
    BuilderInterface -->|implementiert| EngineLoopBuilder[EngineLoopBuilder]
    
    EngineLoopRegistry -->|1 RegisterInitializable| Lifecycle[EngineLifecycle]
    EngineLoopRegistry -->|2 RegisterPreUpdate| Lifecycle
    EngineLoopRegistry -->|3 RegisterUpdate| Lifecycle
    EngineLoopRegistry -->|4 RegisterFixedUpdate| Lifecycle
    EngineLoopRegistry -->|5 RegisterPostUpdate| Lifecycle
    EngineLoopRegistry -->|6 RegisterRenderable| Lifecycle
    EngineLoopRegistry -->|7 RegisterDisposable| Lifecycle

    subgraph Registrierte Verträge
        Target1[IInitializable]
        Target2[IPreTickable]
        Target3[ITickable]
        Target4[IFixedTickable]
        Target5[IPostTickable]
        Target6[IRenderable]
        Target7[IDisposable]
    end

    Module --> Target1
    Module --> Target2
    Module --> Target3
    Module --> Target4
    Module --> Target5
    Module --> Target6
    Module --> Target7
```

- **Klassen**:
    
    - `EngineLifecycle`
        
- **Interfaces**:
    
    - `IEngineLoopRegistry`
        
    - `IInitializable`
        
    - `IPreTickable`
        
    - `ITickable`
        
    - `IFixedTickable`
        
    - `IPostTickable`
        
    - `IRenderable`
        
    - `IDisposable`
        