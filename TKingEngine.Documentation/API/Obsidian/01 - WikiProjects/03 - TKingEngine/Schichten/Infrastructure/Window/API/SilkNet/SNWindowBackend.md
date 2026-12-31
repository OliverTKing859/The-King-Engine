---
Datum: 31.07.2026
Siehe auch:
  - "[[WindowBackend]]"
  - "[[SNWindowDevice]]"
Tags:
  - Documentation
  - Infrastructure
  - Window
  - Backend
---

# 🛠️ Windowing API (SilkNet)

Die Klassen `SilkNetWindowContext` und `SilkNetWindowBackend` bilden die Infrastruktur-Anbindung an die Silk.NET-Bibliothek innerhalb des Windowing-Systems der TKingEngine.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespace**: 
    
    * **Implementierung**: `TKingEngine.Infrastructure.Windowing.API.SilkNet`
        

### ❓ Warum existiert diese Klasse?

* `SilkNetWindowBackend`: Die Klasse existiert als konkrete `IWindowBackend`-Implementierung, um als primäre Infrastruktur-Brücke zwischen der abstrakten Windowing-Schicht der Engine und der konkreten Silk.NET-Bibliothek zu fungieren. Sie dient als einziger Punkt, an dem das unterliegende `SilkNetWindowDevice` instanziiert und verwaltet wird.
    
* `SilkNetWindowContext`: Die Klasse existiert als struktureller Bauplan und Platzhalter (Blueprint) für ein zukünftiges Silk.NET-spezifisches Laufzeit-Zustandsmanagement innerhalb der Infrastrukturschicht.
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IWindowBackend` – *Interface, das von `SilkNetWindowBackend` implementiert wird.*
        
* **Verwendungs- / Erzeugungsbeziehungen**:
    
    * `SilkNetWindowDevice` – *Wird von `SilkNetWindowBackend` im Konstruktor instanziiert und der Eigenschaft `Window` zugewiesen.*
        
    * `WindowConfig` – *Konfigurationsklasse für Fenstereinstellungen, die im Konstruktor von `SilkNetWindowBackend` empfangen und weitergeleitet wird.*
        
    * `RendererConfig` – *Konfigurationsklasse für Renderer-Einstellungen, die im Konstruktor von `SilkNetWindowBackend` empfangen und weitergeleitet wird.*
        
    * `GraphicsBackendSettings` – *Einstellungen für das Grafiks-Backend, die im Konstruktor von `SilkNetWindowBackend` empfangen und weitergeleitet wird.*
        
    * `IWindow` – *Wird über das Property `Window` durch `SilkNetWindowBackend` bereitgestellt.*
        
    * `WindowBackendContext` - *Hält den verzögerten Fenster-Erzeugungskontext.*

* **Klasseneigenschaften**:
    
    * `SilkNetWindowBackend`: `sealed` (kann nicht vererbt werden), `internal`.
        
    * `SilkNetWindowContext`: `sealed` (kann nicht vererbt werden), `internal`.
        

### ❓ Warum wurde diese Architektur entschieden?

* Das Windowing-System benötigt keine separate aktive Kontextschicht wie die Renderer-Architektur, da die Fenstererzeugung synchron abläuft und während der **Activate**-Phase stattfindet.
    
* Die Trennung von Fenster-Lebensdauer, Erzeugung und Backend-Belangen erfolgt über `WindowBackendContext` und `SilkNetWindowBackend`.
    
* Da immer nur genau eine aktive Fensterinstanz existiert und deren Erzeugung synchron während der Activate-Phase erfolgt, ist kein separater Active-Context wie im Rendering-System erforderlich.
    

### ❓ Fehlerverhalten?

Im bereitgestellten Quellcode ist keine explizite Fehlerbehandlung (z. B. `try-catch`) enthalten. Exceptions bei der Instanziierung von `SilkNetWindowDevice` werden an den Aufrufer weitergegeben.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

* `SilkNetWindowBackend`: Nimmt im Konstruktor Konfigurationen (`WindowConfig`, `RendererConfig`, `GraphicsBackendSettings`) entgegen, instanziiert damit direkt ein `SilkNetWindowDevice` und stellt dieses über das Interface-Property `Window` bereit.
    
* `SilkNetWindowContext`: Aktuell ist die Klasse ein leerer Hülle-Platzhalter ohne aktive Logik.
    

### ❓ Welche Prozesse führt sie aus?

1. **Instanziierung (SilkNetWindowBackend):** Erzeugt eine neue Instanz von `SilkNetWindowDevice` unter Weitergabe aller relevanten Konfigurationen und Einstellungen.
    
2. Exponiert die erzeugte Instanz über das Interface `IWindow`.
       
* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: `SilkNetWindowBackend` reicht Konfigurationsdaten an das konkrete Window-Device der Silk.NET-Implementierung weiter.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * `SilkNetWindowBackend`: Erzeugung und Bereitstellung der `IWindow`-Instanz (`SilkNetWindowDevice`).
        
    * `SilkNetWindowContext`: Reservierung der Struktur für zukünftigen Silk.NET-spezifischen Fensterkontextzustand.
        

* **Ausdrücklich nicht verantwortlich für**:
    
    * Die direkte Verwaltung und Logik des Fenster-Lebenszyklus oder der Konstruktionsprozesse (wird von `WindowBackendContext` bzw. `SilkNetWindowDevice` gehandhabt).
        
    * Eingabe
        
    * Events
        
    * Window Lifecycle
        
    * Native Window API
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `WindowConfig windowConfig`
        
    * `RendererConfig rendererConfig`
        
    * `GraphicsBackendSettings graphicsSettings`
        
* **Output**:
    
    * `IWindow Window` (über `SilkNetWindowBackend.Window`)
        
* **Datenfluss**: Konfigurationsparameter fließen bei der Konstruktion von `SilkNetWindowBackend` hinein und werden direkt zur Initialisierung von `SilkNetWindowDevice` verwendet.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Alle Zugriffe auf das Window-Backend erfolgen ausschließlich über den Main Thread. Die Klasse implementiert selbst keine Synchronisationsmechanismen.
    

### ❓ Hat es besondere Performance Regeln?

* Nach der Konstruktion besitzt die Klasse praktisch keinen Laufzeit-Overhead, da sie lediglich die erzeugte Fensterinstanz kapselt und bereitstellt.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* `SilkNetWindowBackend` benötigt gültige Instanzen von `WindowConfig`, `RendererConfig` und `GraphicsBackendSettings` bei der Konstruktion.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* `SilkNetWindowBackend.Window` garantiert ein gültiges, instanziiertes `IWindow`-Objekt nach erfolgreicher Konstruktion.
    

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
    subgraph Infrastructure Layer
        Backend[SilkNetWindowBackend] .->|implementiert| IBackend[IWindowBackend]
        Context[SilkNetWindowContext]
        Device[SilkNetWindowDevice] .->|implementiert| IWin[IWindow]
        
        Backend -->|instanziiert| Device
    end

    subgraph Inputs
        WC[WindowConfig]
        RC[RendererConfig]
        GBS[GraphicsBackendSettings]
    end

    WC -->|Input| Backend
    RC -->|Input| Backend
    GBS -->|Input| Backend
```

* **Interfaces**:
    
    * `IWindowBackend`
        
    * `IWindow`
        
* **Klassen**:
    
    * `SilkNetWindowDevice`
        
    * `WindowConfig`
        
    * `RendererConfig`
        
    * `GraphicsBackendSettings`
        
    * `WindowBackendContext`
        

---

