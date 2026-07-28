---
Datum: 24.07.2026
Aktualisiert: 28.07.2026
tags:
  - Documentation
  - Core
---

# 🩷 Engine-Lifecycle

Die Klasse `EngineLifecycle` bildet den zentralen Runtime-Lifecycle-Dispatcher der Engine. Sie verwaltet und steuert alle Ausführungsphasen registrierter Engine-Systeme – von der einmaligen Initialisierung über frame-basierte Updates bis hin zur geordneten Ressourcenbereinigung.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Core`
    
* **Namespace**:
    
    * **Schnittstellen**: `TKingEngine.Abstractions.Core.Lifecycle`
    
    * **Implementierung**: `TKingEngine.Core.Lifecycle`
    

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um als zentraler Ausführungsknoten (**Execution Hub**) für alle Engine-Systeme zu dienen. Sie stellt sicher, dass Systemaufrufe (Initialisierung, Updates, Rendering, Bereinigung) in einer klar definierten, **deterministischen Reihenfolge** innerhalb des Engine-Loops verarbeitet und entkoppelt verwaltet werden.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

Die Klasse hält und nutzt folgende Abhängigkeiten und Abstraktionen:

* Keine direkten Zeit-Abhängigkeiten.
    
* Zeit-Informationen werden vom `EngineLoop` berechnet und über Lifecycle-Methoden weitergereicht.
    
* **Verträge / Schnittstellen**:
    
    * `IInitializable` (`TKingEngine.Abstractions.Core.Lifecycle`): Registrierung für die einmalige Initialisierungsphase.
        
    * `IPreTickable` (`TKingEngine.Abstractions.Core.Lifecycle`): Registrierung für die Pre-Tick-Phase (Early-Stage Frame-Vorbereitung).
        
    * `ITickable` (`TKingEngine.Abstractions.Core.Lifecycle`): Registrierung für die variable Update-Phase (einmal pro Frame).
        
    * `IFixedTickable` (`TKingEngine.Abstractions.Core.Lifecycle`): Registrierung für die Fixed-Update-Phase (deterministische Simulation mit festem Zeitschritt).
        
    * `IPostTickable` (`TKingEngine.Abstractions.Core.Lifecycle`): Registrierung für die Post-Tick-Phase (Synchronisation und Per-Frame Cleanup).
        
    * `IRenderable` (`TKingEngine.Abstractions.Core.Lifecycle`): Registrierung für die Render-Phase (visuelle Darstellung mit Interpolation).
        
    * `IDisposable` (`System`): Registrierung für die Shutdown-Disposal-Phase.
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        

#### **Schnittstellen-Dokumentationen**

##### `**IInitializable**`

* **Verantwortung**: Vertrag für Komponenten, die eine explizite Einmalkonfiguration beim Systemstart benötigen.
    
* **Zweck**: Allokieren von Ressourcen, Vorbereiten des internen Zustands und Binden von Abhängigkeiten vor dem Eintritt in die Ausführungsschleife.
    
* **Methode**: `Initialize()`
    

##### `**IPreTickable**`

* **Verantwortung**: Vertrag für Komponenten, die eine Vorbereitung vor dem Haupt-Update-Pass erfordern.
    
* **Zweck**: Erfassen von Input-Zuständen, Zurücksetzen flüchtiger Per-Frame-Flags oder Vorbereiten von Datenstrukturen.
    
* **Methode**: `TickPre(double delta)`
    

##### `**ITickable**`

* **Verantwortung**: Vertrag für Komponenten mit kontinuierlicher Frame-Logik.
    
* **Zweck**: Wird genau einmal pro gerendertem Frame ausgeführt und eignet sich für Kamera-, UI-, Audio-, Animations- oder allgemeine Spiellogik, die nicht deterministisch mit festem Zeitschritt laufen muss.
    
* **Methode**: `Tick(double deltaTime)`
    

##### `**IFixedTickable**`

* **Verantwortung**: Vertrag für Komponenten, die in einem festen Simulationsschritt ausgeführt werden müssen.
    
* **Zweck**: Ausführung deterministischer Logik unabhängig von der Bildrate. Geeignet für Physik, Kollisionsberechnung oder andere Simulationen mit konstantem Zeitintervall.
    
* **Methode**: `FixedTick(double fixedDeltaTime)`
    

##### `**IPostTickable**`

* **Verantwortung**: Vertrag für Komponenten zur Synchronisation oder Bereinigung nach Abschluss aller Haupt-Updates.
    
* **Zweck**: Late-Frame-Zustandssynchronisation, Absetzen gesammelter Events oder strukturelles Aufräumen vor dem Rendering.
    
* **Methode**: `TickPost(double delta)`
    

##### `**IRenderable**`

* **Verantwortung**: Vertrag für Objekte, die an der visuellen Frame-Darstellung teilnehmen.
    
* **Zweck**: Rendern des visuellen Zustands mittels Interpolationsfaktor (`alpha`), unabhängig von den Logik-Ticks. Darf den Spiel- oder Simulationszustand nicht verändern.
    
* **Methode**: `Render(double alpha)`
    

### ❓ Warum wurde diese Architektur entschieden?

Der EngineLifecycle fungiert als zentraler Ausführungsknotenpunkt (Execution Hub), um eine deterministische Ausführungsreihenfolge aller registrierten Systeme im Engine-Loop zu garantieren.

* **Gründe für das Design:
    
    * **Entkopplung & Kapselung:** Systeme registrieren sich gezielt für Phasen-Interfaces, ohne dass die Ausführungslogik im Kern des Hauptloops verteilt wird.
        
    * **Deterministische Entsorgung:** Das Herunterfahren erfolgt über ein Stack-Unwind-Prinzip (in umgekehrter Registrierungsreihenfolge), was Fehler durch abhängige, bereits zerstörte Ressourcen verhindert.
        

### ❓ Fehlerverhalten?

* **Exception-Behandlung:** Es ist keine interne `try-catch`-Behandlung innerhalb der Ausführungsschleifen vorhanden. Fehler/Exceptions in den aufgerufen Schnittstellen-Methoden werden direkt an den Aufrufer (Main-Thread / Engine Loop) weitergegeben.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Der `EngineLifecycle` verwaltet interne Listen für jedes Phasen-Interface (`initializables`, `preTickable`, `tickable`, `fixedTickable`, `postTickable`, `render`, `disposables`).

Externe Systeme registrieren sich über dedizierte Register-Methoden. Während des Engine-Loops werden diese Listen sequentiell iteriert und die jeweiligen Phasen-Methoden der Systeme aufgerufen.

### ❓ Welche Prozesse führt sie aus?

1. **Registrierung**: Nimmt Instanzen entgegen und fügt sie den entsprechenden Phasenschlangen hinzu (`Register`, `RegisterPreUpdate`, `RegisterUpdate`, `RegisterPostUpdate`, `RegisterRender`).
    
2. **Initialisierung (`InitializeAll`)**:
    
    * Iteriert durch alle `IInitializable`-Systeme und ruft `.Initialize()` auf.
        
    * Setzt anschließend den `TimeManager` zurück (`timeManager.Reset()`).
        
3. **Pre-Tick (`TickPre`)**: Ruft `.TickPre(delta)` für alle `IPreTickable`-Systeme auf (z. B. für Input-Polling).
    
4. **Tick (`TickUpdate`)**: Ruft `.Tick(delta)` für alle `ITickable`-Systeme auf (einmal pro Frame für variable Laufzeitlogik).
    
5. **Fixed-Tick (`FixedTickUpdate`)**: Ruft `.FixedTick(fixedDeltaTime)` für alle `IFixedTickable`-Systeme auf (null bis mehrfach pro Frame abhängig vom Fixed-Step-Akkumulator).
    
6. **Post-Tick (`TickPost`)**: Ruft `.TickPost(delta)` für alle `IPostTickable`-Systeme auf (z. B. Kamera-Anpassungen oder Synchronisation).
    
7. **Render (`Render`)**: Ruft `.Render(alpha)` für alle `IRenderable`-Systeme auf (Visuelles Rendering und Interpolation).
    
8. **Disposal (`DisposeAll`)**: Iteriert rückwärts durch die Liste der `IDisposable`-Systeme und ruft `.Dispose()` auf.

* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Orchestrierungs- und Dispatching-Aufgaben für die registrierten Systeme und den gesamten Engine-Loop aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für:**
    
    * Registrierung von Systemen in Lifecycle-Phasen.
        
    * Deterministische Reihenfolge der Ausführung.
        
    * Weitergabe der variablen Delta-Zeit, der festen Delta-Zeit sowie des Interpolationsfaktors an die jeweiligen Lifecycle-Phasen.
        
    * Geordnete Bereinigung in umgekehrter Registrierungsreihenfolge.
        
* **Nicht verantwortlich für:**
    
    * Die eigentliche Fachlogik der einzelnen Systeme (z. B. Physik, Input-Polling, Rendering-Implementierung).
        
    * Das Berechnen der Delta-Zeiten oder Akkumulatoren (dies obliegt dem `TimeManager` bzw. externen Loop-Aufrufern).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * Systeminstanzen via `Register(...)`-Methoden.
        
    * Variable Frame-Deltas (`double delta`) bei `TickPre`, `TickUpdate` und `TickPost`.
        
    * Feste Delta-Zeit (`double fixedDeltaTime`) bei `FixedTickUpdate`.
        
    * Interpolationsfaktor (`double alpha` im Bereich [0, 1]) bei `Render`.
        
* **Output**:
    
    * Nicht relevant (führt direkte Methodenaufrufe auf den registrierten Instanzen aus und gibt keine Datenwerte zurück).
        

---

## ⚠️ Verhalten

### ❓ Ist es Multi-Thread Safe oder Main-Thread ONLY?

* **Main-Thread ONLY**.
    
    * Laut Klassendokumentation dürfen Sämtliche Registrierungen und
      Phasenausführungen ausschließlich auf dem Hauptthread ausgeführt werden.
        

### ❓ Hat es besondere Performance Regeln?

* Verwendet primär einfache Index-basierte `for`-Schleifen für die Iteration über die Systemlisten,
  um Speicherallokationen (wie Generatoren/Enumerator-Objekte) während des laufenden Loops zu vermeiden.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Benötigt eine gültige Logger-Instanz.
    
* Alle registrierten Systeme müssen die jeweiligen Lifecycle-Verträge implementieren.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Deterministische Reihenfolge:** Vorwärtsausführung bei Update- und Render-Phasen in exakter Registrierungsreihenfolge.
    
* **LIFO-Disposal:** Die Bereinigung (`DisposeAll`) garantiert die Abarbeitung in exakt umgekehrter Reihenfolge der Registrierung.
      

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Klasse verwaltet und treibt selbst den **Runtime-Lifecycle-Cycle** an.

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie steuert und durchläuft folgende Phasen:

1. **Initialization Phase**: `InitializeAll()`
    
2. **PreTick Phase**: `TickPre(delta)`
    
3. **Tick Phase**: `TickUpdate(delta)`
    
4. **Fixed-Tick Phase**: `FixedTickUpdate(fixedDeltaTime)` (0 bis n-mal pro Frame)
    
5. **PostTick Phase**: `TickPost(delta)`
    
6. **Render Phase**: `Render(alpha)`
    
7. **Dispose Phase**: `DisposeAll()` (in umgekehrter Reihenfolge)
    

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn der Cycle nicht aufgerufen oder abgearbeitet wird, werden registrierte Systeme nicht initialisiert,
erhalten keine Frame-Updates/Physik-Ticks und werden beim Beenden der Engine nicht sauber aufgeräumt,
was zu uninitialisierten Zuständen, stehender Logik oder Speicherlecks führt.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Code-Snippet

```mermaid
graph TD
    EngineLoop[Engine Loop / Main Thread] -->|1 InitializeAll| Lifecycle[EngineLifecycle]
    Lifecycle -->|Initialisiert| InitSystems[IInitializable.Initialize]

    subgraph Per-Frame Execution Loop
        EngineLoop -->|2 TickPre| Lifecycle
        Lifecycle -->|Dispatch delta| PreTickSystems[IPreTickable.TickPre]

        EngineLoop -->|3 TickUpdate| Lifecycle
        Lifecycle -->|Dispatch delta| TickSystems[ITickable.Tick]

        EngineLoop -->|4 FixedTickUpdate| Lifecycle
        Lifecycle -->|Dispatch fixedDeltaTime| FixedSystems[IFixedTickable.FixedTick]

        EngineLoop -->|5 TickPost| Lifecycle
        Lifecycle -->|Dispatch delta| PostTickSystems[IPostTickable.TickPost]

        EngineLoop -->|6 Render| Lifecycle
        Lifecycle -->|Dispatch alpha| RenderSystems[IRenderable.Render]
    end

    EngineLoop -->|7 Shutdown / DisposeAll| Lifecycle
    Lifecycle -->|Dispatch reverse| DisposeSystems[IDisposable.Dispose]
```

Das Diagramm beschreibt den Daten- und Ausführungsfluss von der Registrierung der Systeme über die zyklischen Frame-Updates bis hin zum geordneten Abbau beim Shutdown.

---
## 📂 Verweise

```mermaid
graph TD
    EngineLifecycle[EngineLifecycle Class] -->|verwendet| TimeManager[TimeManager Class]
    EngineLifecycle .-> IInitializable[IInitializable Interface]
    EngineLifecycle .-> IPreTickable[IPreTickable Interface]
    EngineLifecycle .-> ITickable[ITickable Interface]
    EngineLifecycle .-> IFixedTickable[IFixedTickable Interface]
    EngineLifecycle .-> IPostTickable[IPostTickable Interface]
    EngineLifecycle .-> IRenderable[IRenderable Interface]
    EngineLifecycle .-> IDisposable[IDisposable Interface]
```

* **Klassen**: `TimeManager`
    
* **Interfaces**:
    
    * `IInitializable`,
        
    * `IPreTickable`,
        
    * `ITickable`,
        
    * `IFixedTickable`,
        
    * `IPostTickable`,
        
    * `IRenderable`,
        
    * `IDisposable`
        

---
