---
Datum: 26.07.2026
tags:
  - Documentation
  - Core
---

# 🔄 Engine-Loop

Die Klasse `EngineLoop` stellt die primäre Ausführungsschleife (Main Loop) der Engine dar. Sie verknüpft Plattform-Fensterereignisse direkt mit dem internen Lifecycle-Tick-System sowie den Spiel-Update-Zyklen.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

- **Engine Layer**: `Core`
    
- **Namespace**: `TKingEngine.Core.Loop`
    

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als Bindeglied zwischen den nativen Plattform-Ereignissen eines Fensters (`IWindowHost`) und dem internen Ausführungs- und Frame-Lifecycle der Engine. Sie stellt sicher, dass Systeminitialisierungen, variable Frame-Updates, deterministische Festschritt-Ticks (Fixed Updates), Rendering mit Interpolation und geordnetes Herunterfahren in der korrekten Reihenfolge und Abhängigkeit ausgeführt werden.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

- **Verträge / Schnittstellen**:
    - `IWindowHost` – _Abstraktion des Plattformfensters und Quelle der Engine-Lifecycle-Ereignisse wie `Loaded`, `Updated`, `Rendered`, `OnResize` und `OnClose`.
        
    - `IGame` – _Spieleinstiegspunkt für variable Updates (`Update`) und deterministische Fixed-Step-Updates (`FixedUpdate`)._
        
    - `ITimeUpdater` – _Verantwortlich für das Fortschreiben des Runtime-Zeitstatus innerhalb eines Frames._
        
- **Abhängigkeiten / Feld-Komponenten**:
    - `EngineContext` – _Zentraler Runtime-Kontext, welcher gemeinsame Engine-Dienste wie `ITime`, `IFixedTime` und den Event-Bus bereitstellt._
        
    - `EngineLifecycle` – _Verteilt Lifecycle-Aufrufe an registrierte Engine-Systeme und verwaltet deren Ausführungsphasen._
        
    - `ITime` – _Stellt aktuelle Frame-Zeit-Informationen wie Delta-Time bereit._
        
    - `IFixedTime` – _Verwaltet deterministische Fixed-Step-Simulation, Tick-Akkumulation und Interpolation._
        
- **Klasseneigenschaften**:
    - `sealed` (Kann nicht vererbt werden).
        

### ❓ Warum wurde diese Architektur entschieden?

Die Entkopplung von Plattformfenster-Events und interner Engine-Logik erlaubt eine saubere Trennung der Verantwortlichkeiten. Fensterereignisse treiben die Schleife direkt an, während `EngineLoop` die Zeitfortschaltung und die Verteilung an `IGame` sowie `EngineLifecycle` koordiniert.

- **Alternativen (Entscheidung)**: Die direkte Einbettung von Rendering- und Logikroutinen in ein spezifisches Fenstersystem wurde verworfen, um eine plattformunabhängige Abstraktion über `IWindowHost` zu ermöglichen.
    

### ❓ Fehlerverhalten?

Im bereitgestellten Quellcode ist keine explizite Fehlerbehandlung (z. B. `try-catch`) implementiert. Es erfolgt keine lokale Ausnahmebehandlung innerhalb von `EngineLoop`. Ausnahmen propagieren zum jeweiligen Aufrufer bzw. Plattform-Backend.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Nach dem Aufruf von `Run()` registriert `EngineLoop` seine internen Callback-Methoden an den Ereignissen des `IWindowHost`. Die Plattform-Fensterschleife ruft anschließend abhängig vom Betriebssystem und Fensterstatus die entsprechenden Callbacks auf. `EngineLoop` selbst enthält keine eigene Zeitberechnung und keine Simulationslogik. Stattdessen koordiniert die Klasse die Reihenfolge zwischen `ITimeUpdater`, `EngineContext`, `IGame` und `EngineLifecycle`. Die Klasse bildet damit die zentrale Ablaufsteuerung zwischen Plattformereignissen und der internen Engine-Ausführung.

### ❓ Welche Prozesse führt sie aus?

1. **Run**:

    - Registriert die Engine-Callbacks (`OnLoad`, `OnUpdate`, `OnRender`, `OnResize`, `OnClose`) am Plattformfenster.
        
    - Übergibt anschließend die Kontrolle an die native Fenster-Message-Loop von `IWindowHost`.
        
2. **OnLoad**:
    
    - Zentriert das Fenster über `window.Center()`.
        
    - Setzt den Runtime-Zeitstatus über `ITimeUpdater.Reset()` zurück.
        
    - Initialisiert alle registrierten Systeme über `EngineLifecycle.InitializeAll()`.
        
3. **OnUpdate(double delta)**:
    
    - Aktualisiert den Runtime-Zeitstatus über `ITimeUpdater.BeginFrame(delta)`.
        
    - Liest die aktuelle variable Frame-Zeit aus `EngineContext.Time`.
        
    - Führt die Pre-Tick-Phase über `EngineLifecycle.TickPre()` aus.
        
    - Konsumiert verfügbare Fixed-Step-Ticks über `IFixedTime.ConsumeFixedTicks()`.
        
    - Führt für jeden Fixed-Step zuerst `IGame.FixedUpdate()` und anschließend `EngineLifecycle.TickUpdate()` aus.
        
    - Führt danach das variable Spielupdate über `IGame.Update()` aus.
        
    - Beendet den Frame-Update-Ablauf mit `EngineLifecycle.TickPost()`.
        
4. **OnRender(double delta)**:
    
    - Liest den aktuellen Interpolationswert aus `IFixedTime`.
        
    - Übergibt diesen Wert an `EngineLifecycle.Render()`, damit registrierte Systeme ihren visuellen Zustand interpoliert darstellen können.
        
5. **OnResize(Vec2D size)**:
    
    - Erstellt ein `WindowResizedEvent`.
        
    - Veröffentlicht dieses Ereignis über den Event-Bus aus `EngineContext`.
        
    - Die eigentliche Reaktion auf Größenänderungen bleibt bei den entsprechenden Modulen.
        
6. **OnClose**:
    
    - Startet den Shutdown-Prozess.
        
    - Führt die registrierten Disposal-Systeme über `EngineLifecycle.DisposeAll()` in umgekehrter Registrierungsreihenfolge aus.
        

- **Was darf sie nicht tätigen?**
    
    - Sie darf keine eigene Zeitberechnung durchführen.
        
    - Sie darf keine Fixed-Step-Logik implementieren.
        
    - Sie darf keine Spiel- oder Subsystemlogik direkt ausführen.
        
    - Sie darf keine plattformspezifische Fenster- oder Grafikverwaltung übernehmen.
        

- **Macht sie für eine andere Klasse Aufgaben oder für sich?
    
    - `EngineLoop` fungiert als Orchestrator zwischen Plattform-Fenster, Zeitverwaltung, Spielinstanz und Engine-Lifecycle.
        
    - Die eigentliche Verarbeitung bleibt in den spezialisierten Komponenten gekapselt.

### ❓ Welche Verantwortungen besitzt die Klasse?

- **Verantwortlich für**:
    
    - Verbindung der Plattform-Fensterereignisse mit den internen Engine-Callbacks.
        
    - Korrekte Reihenfolge der Frame- und Lifecycle-Ausführung.
        
    - Auslösen der Initialisierung registrierter Systeme.
        
    - Fortschreiben des Runtime-Zeitstatus über `ITimeUpdater`.
        
    - Koordination des Fixed-Step-Verbrauchs über `IFixedTime`.
        
    - Weiterleitung von `Update`, `FixedUpdate` und Rendering an die entsprechenden Systeme.
        
    - Veröffentlichung von Fensterereignissen über den Event-Bus.
        
    - Einleitung des kontrollierten Engine-Shutdowns.
        

- **Ausdrücklich nicht verantwortlich für**:
    
    - Berechnung von Zeitwerten und Delta-Time.
        
    - Verwaltung von Fixed-Step-Akkumulatoren.
        
    - Implementierung von Spielmechaniken oder Physik.
        
    - Registrierung einzelner Systeme im Lifecycle.
        
    - Verwaltung von Fensterressourcen oder Grafikschnittstellen.
        
    - Speicherung von globalem Runtime-Zustand außerhalb des `EngineContext`.
        


### ❓ Welche IO-Daten (Input & Output) fließen durch?

- **Input**:
    
    - Fensterereignisse von `IWindowHost`.
        
    - Frame-Delta-Zeit (`double delta`) aus dem Update-Event.
        
    - Render-Delta-Zeit aus dem Render-Event.
        
    - Fenstergröße (`Vec2D<int>`) bei Größenänderungen.
        


- **Output**:
    
    - Lifecycle-Aufrufe an registrierte Engine-Systeme.
        
    - `Update` und `FixedUpdate` Aufrufe an `IGame`.
        
    - `WindowResizedEvent` über `EngineContext.Events`.
        
    - Interpolationswert (`alpha`) an die Render-Phase.
        

---

## ⚠️ Verhalten

### ❓ Ist es Multi-Thread Safe oder Main-Thread ONLY?

- **Main-Thread ONLY**. Sowohl die Methode `Run()` als auch sämtliche Event-Callbacks (`OnLoad`, `OnUpdate`, `OnRender`, `OnResize`, `OnClose`) müssen strikt auf dem Hauptthread der Anwendung ausgeführt werden.
    

### ❓ Hat es besondere Performance Regeln?

- `OnUpdate` und `OnRender` werden pro Frame ausgeführt. Sie vermeiden neue Allokationen; Daten werden in bestehende Instanzen übergeben oder als Structs (wie `WindowResizedEvent`) auf dem Stack übermittelt.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

- `EngineContext` muss mit gültigen Runtime-Diensten initialisiert sein.
    
- `ITimeUpdater`, `ITime`, und `IFixedTime` müssen eine gültige Zeitverwaltung bereitstellen.
    
- `IWindowHost` muss vor dem Aufruf von `Run()` korrekt erstellt und konfiguriert sein.
    
- `IGame` muss eine gültige Spielinstanz bereitstellen.
    
- Alle Methoden müssen ausschließlich aus dem Hauptthread aufgerufen werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

Alle Lifecycle-Aufrufe erfolgen ausschließlich über `EngineLoop`.

- **Initialisierungsgarantie**: `Lifecycle.InitializeAll()` wird vor Beginn der ersten Frame-Updates in `OnLoad` ausgeführt.
    
- **Fixed-Step-Garantie**: `game.FixedUpdate` und `Lifecycle.TickUpdate` werden ausschließlich anhand der von `IFixedTime` bereitgestellten Tick-Anzahl ausgeführt.
    
- **Teardown-Garantie**: `Lifecycle.DisposeAll()` wird beim Schließen des Fensters in `OnClose` ausgelöst.
    

---

## 🩷 Cycle
### ❓ Was ist ihr Cycle?
`EngineLoop` bildet den zentralen Ablaufzyklus zwischen Plattformereignissen und Engine-Runtime:

1. **Initialization**
    - `IWindowHost.Loaded`
        - ➔ `window.Center()`
        - ➔ `ITimeUpdater.Reset()`
        - ➔ `EngineLifecycle.InitializeAll()`
            
2. **Frame Update**
    -  `IWindowHost.Updated`
        -  ➔ `ITimeUpdater.BeginFrame()`
        -  ➔ `EngineLifecycle.TickPre()`
            
3. **Fixed Simulation**
    - `IFixedTime.ConsumeFixedTicks()`
        - ➔ `IGame.FixedUpdate()`
        - ➔ `EngineLifecycle.TickUpdate()`
            
4. **Variable Update**
    - `IGame.Update()`
        - ➔ `EngineLifecycle.TickPost()`
            
5. **Rendering**
    - `IWindowHost.Rendered`
        - ➔ `IFixedTime.GetInterpolationAlpha()`
        - ➔ `EngineLifecycle.Render()`

6. **Shutdown**
    - `IWindowHost.OnClose`
        - ➔ `EngineLifecycle.DisposeAll()`
            

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

`EngineLoop` stellt die zentrale Ablaufkoordination dar. Sie verbindet externe Plattformereignisse mit den internen Engine-Phasen und stellt sicher, dass Zeit-Aktualisierung, Simulation, Gameplay, Rendering und Shutdown in der vorgesehenen Reihenfolge ausgeführt werden. 
### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn `EngineLoop` nicht läuft, werden keine Plattformereignisse verarbeitet. Dadurch werden keine Frames aktualisiert, keine Systeme initialisiert, keine Simulation ausgeführt und kein kontrollierter Shutdown durchgeführt.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

```
[IWindowHost Events] ➔ OnLoad / OnUpdate / OnRender / OnResize / OnClose ➔ EngineLoop ➔ EngineLifecycle & IGame
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
graph TD
    WindowHost[IWindowHost] -->|1 Loaded| OnLoad[EngineLoop.OnLoad]
    WindowHost -->|2 Updated| OnUpdate[EngineLoop.OnUpdate]
    WindowHost -->|3 Rendered| OnRender[EngineLoop.OnRender]
    WindowHost -->|4 OnResize| OnResize[EngineLoop.OnResize]
    WindowHost -->|5 OnClose| OnClose[EngineLoop.OnClose]

    OnLoad -->|InitializeAll| Lifecycle[EngineLifecycle]
    OnLoad -->|Center| WindowHost

    OnUpdate -->|BeginFrame| TimeUpdater[ITimeUpdater]
    TimeUpdater --> ContextTime[EngineContext.Time]
    OnUpdate -->|TickPre| Lifecycle
    OnUpdate -->|ConsumeFixedTicks| FixedTime[EngineContext.FixedTime]
    OnUpdate -->|FixedUpdate| Game[IGame]
    OnUpdate -->|TickUpdate| Lifecycle
    OnUpdate -->|Update| Game
    OnUpdate -->|TickPost| Lifecycle
    OnRender -->|GetInterpolationAlpha| FixedTime
    OnRender -->|Render| Lifecycle

    OnResize -->|Publish WindowResizedEvent| EventBus[EngineContext.Events]

    OnClose -->|DisposeAll| Lifecycle
```

- **Klassen**:
    
    - `EngineLifecycle`
        
    - `EngineContext`
        
    - `ITimeUpdater`
    - `ITime`
    - `IFixedTime`
        
- **Interfaces**:
    
    - `IWindowHost`
        
    - `IGame`
        
- **Events / Datenstrukturen**:
    
    - `WindowResizedEvent`
        
    - `Vec2D<int>`