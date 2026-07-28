---
Datum: 26.07.2026
tags:
  - Documentation
  - Core
---

# 🧱 Engine-Frame-Cycle & I-Engine-Frame-Cycle

Die Schnittstelle `IEngineFrameCycle` und ihre Implementierung `EngineFrameCycle` bilden das zentrale Framework-Modul zur Messung von Echtzeit-Frame-Abständen (Delta-Time), zur Verwaltung des fortlaufenden Frame-Zählers (`FrameId`) und zur Erzeugung von unveränderlichen Frame-Kontext-Snapshots (`FrameContext`).

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

- **Engine Layer**: `Abstractions` / `Core`
    
- **Namespace**:
    
    - **Schnittstelle**: `TKingEngine.Abstractions.Core.Frame`
        
    - **Implementierung**: `TKingEngine.Core.Frame`
        

### ❓ Warum existiert diese Klasse?

Die Schnittstelle und Implementierung existieren zur Kapselung des Frame-Grenzzyklus innerhalb der Engine. Sie erzeugen einen konsistenten `FrameContext` Snapshot, welcher zeitliche Informationen (`DeltaTime`), Fixed-Step-Interpolation (`Alpha`) und die aktuelle Frame-ID zusammenführt.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

- **Verträge / Schnittstellen**:
    
    - `IEngineFrameCycle` – _`EngineFrameCycle` implementiert den Vertrag von `IEngineFrameCycle` und bildet die konkrete Runtime-Instanz zur Verwaltung der Frame-Grenzen._
        
    - ITime - _Stellt die aktuelle variable Frame-Zeit (`DeltaTime`) bereit, welche zuvor durch den zentralen Time-Update-Prozess aktualisiert wurde._
        
    - IFixedTime - _Stellt Informationen über die Fixed-Step-Simulation bereit und liefert insbesondere den aktuellen Interpolationsfaktor für die Rendering-Phase._
        
    - IFrameTime - _Stellt die fortlaufende Frame-ID bereit und fungiert als zentrale Quelle für die Frame-Identifikation._
        
- **Ausgabe- & Datenstrukturen**:
    
    - `FrameContext` – _Dient als unveränderlicher Snapshot des aktuellen Frame-Zustands und wird von `EngineFrameCycle` beim Beginn eines Frames erzeugt und an nachfolgende Verarbeitungsschritte weitergegeben._
        
- **Klasseneigenschaften**:
    
    - `sealed` (Kann nicht vererbt werden).
        

### ❓ Warum wurde diese Architektur entschieden?

Durch die Trennung von Frame-Zyklus-Verwaltung und konkreten Grafik-Backends (wie Vulkan) bleibt die Zeit- und Frame-Messung plattform- und API-unabhängig. `EngineFrameCycle` verwaltet rein die zeitlichen und sequenziellen Kennzahlen, während grafische Details wie Fensterbreite und -höhe bewusst ausgeklammert bleiben.

- **Alternativen (Entscheidung)**: Die direkte Verwaltung von Swapchain- und Render-Target-Größen innerhalb des Frame-Cycles wurde verworfen; diese Daten obliegen spezialisierten Modulen (z. B. `VulkanSwapchain`).
    

### ❓ Fehlerverhalten?

Im bereitgestellten Quellcode ist keine explizite Fehlerbehandlung (z. B. `try-catch`) enthalten. Die Klasse enthält keine explizite Ausnahmebehandlung. Die verwendeten Zeit-Operationen bestehen ausschließlich aus `DateTime.UtcNow` und einfacher Zeit-Differenzbildung.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`EngineFrameCycle` definiert die Grenzen eines einzelnen Frame-Zyklus innerhalb der Engine. Beim Aufruf von `BeginFrame()` werden die aktuell verfügbaren Zeitinformationen aus den injizierten Zeitabstraktionen ausgelesen und zu einem konsistenten `FrameContext` zusammengeführt.

### ❓ Welche Prozesse führt sie aus?

1. **Frame-Eröffnung (`BeginFrame`)**
    
    Beim Start eines neuen Frames liest `EngineFrameCycle` die aktuelle Frame-ID aus `IFrameTime`, die vergangene Frame-Zeit aus `ITime` sowie den aktuellen Fixed-Step-Interpolationswert aus `IFixedTime`.
    
    Diese Informationen werden anschließend in einem neuen `FrameContext` gespeichert und als unveränderlicher Snapshot an den Aufrufer zurückgegeben.
    
2. **Frame-Abschluss (`EndFrame`)**
    
    Nach Abschluss der Frame-Verarbeitung wird `EndFrame()` aufgerufen. Die Methode besitzt aktuell keine aktive Funktionalität, dient jedoch als definierter Lifecycle-Punkt für zukünftige Aufgaben wie Ressourcenbereinigung, GPU-Synchronisation oder Frame-End-Hooks.

- **Was darf sie nicht tätigen?**: Sie darf keine Render-Befehle direkt an die Grafikkarte senden und keine Fenster-Dimensionen verwalten.
    
- **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellt die zeitliche und sequenzielle Frame-Grundlage für das Gesamtsystem und Render-Pipelines bereit.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

- **Verantwortlich für**:

    - `EngineFrameCycle` ist verantwortlich für die Definition des Frame-Lifecycle-Einstiegspunktes innerhalb der Engine.
        
    - Die Klasse erzeugt einen konsistenten `FrameContext`, welcher alle relevanten Informationen für einen einzelnen Frame zusammenfasst.
        
    - Sie stellt sicher, dass Rendering- und andere Frame-basierte Systeme mit einem einheitlichen Snapshot des aktuellen Frame-Zustands arbeiten können.
        
    - Sie kapselt die Schnittstelle zwischen dem allgemeinen Engine-Frame-Ablauf und den zugrunde liegenden Zeit-Abstraktionen.
        

- **Ausdrücklich nicht verantwortlich für**:
    
    - `EngineFrameCycle` ist nicht verantwortlich für die Berechnung von `DeltaTime`. Diese Aufgabe übernimmt das zentrale Time-System (`ITime`).
        
    - Die Klasse verwaltet keine Frame-ID selbst. Die Vergabe und Verwaltung der Frame-Identifikation erfolgt über `IFrameTime`.
        
    - Sie ist nicht für die Berechnung oder Ausführung von Fixed-Step-Simulationen zuständig. Diese Verantwortung liegt beim Fixed-Time-System (`IFixedTime`) und den entsprechenden Update-Phasen der Engine.
        
    - Die Klasse verwaltet keine Fenster-Größen oder Plattformzustände. Informationen über Fenster-Änderungen werden durch das Window-System erfasst und über Events an interessierte Systeme weitergegeben.
        
    - Sie besitzt keine Verantwortung für Render-Befehle, GPU-Ressourcen oder `Swapchain`-Verwaltung. Diese Aufgaben liegen bei den jeweiligen Rendering-Backends.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

- **Input**:
    
    `EngineFrameCycle` erhält keine direkten Parameter beim Öffnen eines Frames. Stattdessen liest die Klasse die benötigten Daten aus den injizierten Engine-Diensten.
    
    Dabei werden folgende Informationen verwendet:
    
    - Die aktuelle Frame-ID wird über `IFrameTime` bezogen.
        
    - Die vergangene Frame-Zeit wird über `ITime` gelesen.
        
    - Der Interpolationsfaktor der Fixed-Step-Simulation wird über `IFixedTime` abgefragt.
        
- **Output**:
    
    Als Ergebnis erzeugt `EngineFrameCycle` eine neue `FrameContext`-Instanz.
    
    Dieser Snapshot enthält den Zustand des aktuellen Frames und stellt folgende Informationen bereit:
    
    - eindeutige Frame-ID,
        
    - vergangene Frame-Zeit,
        
    - Fixed-Step-Interpolationswert,
        
    - reservierte Frame-Dimensionsfelder.
        
    
- Die Fenster-Größe wird nicht durch `EngineFrameCycle` bestimmt. Sie gehört zur Verantwortung des Window-Systems und wird unabhängig über Plattformereignisse verteilt.
        
- **Datenfluss**: Der Interpolationswert `alpha` wird übergeben, mit der intern berechneten Delta-Zeit und der neuen `FrameId` kombiniert und als `FrameContext` an den Aufrufer ausgegeben.
    

---

## ⚠️ Verhalten

### ❓ Ist es Multi-Thread Safe oder Main-Thread ONLY?

- **Main-Thread ONLY**. Die Klasse selbst besitzt keinen veränderlichen Laufzeitstatus. Die Main-Thread-Beschränkung ergibt sich aus der Verwendung der zugrunde liegenden Engine-Time-Systeme und der sequentiellen Frame-Ausführung.
    

### ❓ Hat es besondere Performance Regeln?

- Pro Frame wird ein neuer `FrameContext` Snapshot erzeugt. Die enthaltenen Werte sind einfache Werttypen, wodurch die Erstellung minimalen Overhead verursacht.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

Für die Erstellung und Nutzung von `EngineFrameCycle` müssen gültige Implementierungen der benötigten Zeit-Abstraktionen vorhanden sein.

Die Klasse benötigt:
    
- eine Instanz von `ITime`, welche während der Frame-Verarbeitung aktuelle Zeit-Informationen bereitstellt,
    
- eine Instanz von `IFixedTime`, welche den Zustand der Fixed-Step-Simulation und die Interpolation liefert,
    
- eine Instanz von `IFrameTime`, welche die aktuelle Frame-ID verwaltet.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

- **Monotonie-Garantie**: `FrameId` steigt mit jedem Aufruf von `BeginFrame` streng monoton an ($1, 2, 3, \dots$).
    
- **Immutabilität**: Der zurückgegebene `FrameContext` dient als fester Snapshot für den aktuellen Frame-Durchlauf.
    
- **Snapshot-Konsistenz**: Jeder Aufruf von `BeginFrame()` erzeugt einen konsistenten Zustand aller Frame-relevanten Werte zum Zeitpunkt der Frame-Eröffnung.
    
- **Single Source of Truth**: Zeit-Informationen werden ausschließlich von den jeweiligen Time-Abstraktionen bereitgestellt. `EngineFrameCycle` besitzt keine eigene Zeit-Logik.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

`EngineFrameCycle` beschreibt den Lebenszyklus eines einzelnen Frames innerhalb der Engine.

Ein Frame durchläuft dabei folgende Schritte:

1. **Frame Begin**
    
    Der Frame wird durch `BeginFrame()` eröffnet. Die aktuellen Zeitinformationen und der Frame-Zustand werden aus den Engine-Diensten gelesen und in einem `FrameContext` Snapshot zusammengeführt.
    
2. **Frame Processing**
    
    Der erzeugte `FrameContext` wird während der weiteren Frame-Verarbeitung von Rendering- und Engine-Systemen verwendet.
    
3. **Frame End**
    
    Nach Abschluss der Frame-Verarbeitung wird `EndFrame()` aufgerufen. Dieser Schritt beendet den aktuellen Frame-Zyklus und bietet einen Erweiterungspunkt für zukünftige Abschlussoperationen.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

`EngineFrameCycle` stellt die formale Grenze zwischen zwei aufeinanderfolgenden Frames dar. Sie sorgt dafür, dass alle Systeme innerhalb eines Frames mit einem definierten und konsistenten Zustand arbeiten können.

Die Klasse verbindet dabei die verschiedenen Zeitquellen der Engine mit dem allgemeinen Frame-Ablauf, ohne selbst Zeitverwaltung oder Rendering-Aufgaben zu übernehmen.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn `BeginFrame()` nicht ausgeführt wird, existiert kein aktueller `FrameContext` für die Frame-Verarbeitung. Dadurch fehlen nachfolgenden Systemen die benötigten Informationen über den aktuellen Frame-Zustand.

Wenn `EndFrame()` zukünftig benötigte Abschlussoperationen enthalten sollte, würde ein fehlender Aufruf dazu führen, dass diese Operationen nicht ausgeführt werden.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

```
[System Time / DateTime] ➔ EngineFrameCycle (BeginFrame) ➔ [FrameContext Snapshot] ➔ [EndFrame]
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
graph TD

Loop[EngineLoop]

Loop -->|BeginFrame| Cycle[EngineFrameCycle]

Time[ITime]
Fixed[IFixedTime]
Frame[IFrameTime]

Time --> Cycle
Fixed --> Cycle
Frame --> Cycle

Cycle -->|Creates Snapshot| Context[FrameContext]

Context --> Render[Render Systems]

Render -->|EndFrame| Cycle
```

- **Interfaces**:
    
    - `IEngineFrameCycle`
        
- **Datenstrukturen**:
    
    - `FrameContext`
