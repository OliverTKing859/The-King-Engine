---
Datum: 31.07.2026
Siehe auch:
  - "[[SNWindowBackend]]"
  - "[[SNWindowDevice]]"
Tags:
  - Documentation
  - Infrastructure
  - Window
  - Backend
  - Resolver
---

# 🛠️ Window Backend Resolution Subsystem

> **Historischer Architekturstand:** Aktive Contracts und Implementierungen liegen unter `TKingEngine.Infrastructure/Window/Backend`. Root übergibt `WindowBackendSettings.Provider`; konkrete Provider-Typen werden ausschließlich innerhalb von Infrastructure aufgelöst.

Das Subsystem zur Auflösung von Fenster-Backends (bestehend aus `WindowBackendResolver`, `WindowBackendContext` und `WindowBackendServices`) bildet die zentrale Kompositionsschicht für die Erzeugung und Auflösung plattformspezifischer Fenster-Backends innerhalb der **TKingEngine**.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure` / `Abstractions`
    
* **Namespace**:
    
    * **Schnittstellen**: 
        
        * `TKingEngine.Abstractions.Infrastructure.Windowing.Backend`
            
    * **Implementierungen**: 
        
        * `TKingEngine.Infrastructure.Windowing.Backend`
            

### ❓ Warum existiert diese Klasse?

Das Subsystem existiert, um eine Entkopplung zwischen der zentralen Engine-Konfiguration und der konkreten Instanziierung plattformabhängiger Windowing-APIs (z. B. Silk.NET) zu schaffen. Es verzögert (deferred resolution) die konkrete Fenstererzeugung, bis sämtliche zur Backend-Erzeugung benötigten Laufzeitabhängigkeiten (Konfigurationen und Diagnostikdienste) verfügbar sind.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IWindowBackendResolver` – *Vertrag für das Auflösen abstrakter Backend-Einstellungen zu konkreten `IWindowBackend`-Instanzen.*
        
    * `IWindowBackendServices` – *Factory-Vertrag zur Erzeugung vorkonfigurierter Resolver-Instanzen.*
        
* **Implementierte Klassen**:
    
    * `WindowBackendResolver` implementiert `IWindowBackendResolver` (*sealed*).
        
    * `WindowBackendServices` implementiert `IWindowBackendServices` (*sealed*).
        
    * `WindowBackendContext` (*sealed*) – *Reiner Daten-Kontextbehälter.*
        
* **Klasseneigenschaften**:
    
    * `WindowBackendResolver` ist `sealed` (Kann nicht vererbt werden).
        
    * `WindowBackendServices` ist `sealed` (Kann nicht vererbt werden).
        
    * `WindowBackendContext` ist `sealed` (Kann nicht vererbt werden).
        

#### **Schnittstellen-Dokumentationen**

##### `IWindowBackendResolver`
Definiert den Mechanismus zur Auswertung von `WindowBackendSettings` und `WindowConfig`, um eine betriebsbereite `IWindowBackend`-Instanz zu liefern.

##### `IWindowBackendServices`
Bietet eine Fabrikschnittstelle (`CreateResolver`), um einen `IWindowBackendResolver` auf Basis der Konfigurationen zu erstellen, ohne dass aufrufende Module interne Kontextobjekte direkt zusammenbauen müssen.

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur mit Service-Factory, Kontextbehälter und Pattern-Matching-Resolver wurde gewählt, um die Erzeugung konkreter Backends von der Engine-Initialisierung zu trennen.

**Gründe für das Design:**

* **Kapselung & Sicherheit:** Konkrete Backend-Abhängigkeiten (z. B. SilkNet-Klassen) bleiben hinter Abstraktionen verborgen.
    
* **Erweiterbarkeit:** Neue Fenster-Backends (z. B. GLFW) können durch Einfügen eines neuen Switch-Cases im Resolver ergänzt werden, ohne die Schnittstellen der Aufrufer anzupassen.
    
* **Verzögerte Ausführung:** Die Zusammenfassung von Konfigurationen im `WindowBackendContext` erlaubt das spätere Erstellen von Fensterinstanzen mit vollständigen Grafik- und Renderer-Abhängigkeiten.
    

### ❓ Fehlerverhalten?

* **`WindowBackendResolver.Resolve`**: Tritt ein nicht unterstützter oder unbekannter Typ von `WindowBackendSettings` auf, ruft der Resolver die private Methode `ThrowUnsupportedSettings` auf.
    
* **Exception-Typ**: Es wird eine `NotSupportedException` geworfen, die den Namen des nicht unterstützten Settings-Typs enthält.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`WindowBackendServices.CreateResolver` nimmt die Konfigurationsparameter entgegen, verpackt sie in einen `WindowBackendContext` und instanziiert damit einen `WindowBackendResolver`. Dieser nimmt bei Aufruf von `Resolve()` das konkrete `WindowBackendSettings`-Objekt entgegen und entscheidet über einen Switch-Ausdruck, welches konkrete Backend (z. B. `SilkNetWindowBackend`) konstruiert und zurückgegeben wird.

### ❓ Welche Prozesse führt sie aus?

1. **CreateResolver (`WindowBackendServices`)**: Bündelt `WindowConfig`, `RendererConfig`, `GraphicsBackendSettings` und `ILogger` in eine neue `WindowBackendContext`-Instanz und gibt einen `WindowBackendResolver` zurück.
    
2. **Resolve (`WindowBackendResolver`)**:
    
    * Welches Settings-Objekt übergeben wurde, wird ausgewertet (z. B. `SilkNetWindowSettings`).
        
    * Instanziiert das entsprechende Backend (z. B. `SilkNetWindowBackend`) unter Weitergabe der Konfigurationen aus dem Kontext sowie der typspezifischen `WindowConfig`.
        
    * Wirft bei unbekannten Typen eine `NotSupportedException`.
        
    * Das Settings-Objekt wird ausgewertet und auf die passende Backend-Implementierung abgebildet. Anschließend wird die entsprechende Backend-Instanz unter Verwendung des `WindowBackendContext` konstruiert.
        
* **Was darf sie nicht tätigen?**: Das Subsystem führt keine direkte Fensterverwaltung, kein Rendering und keine Nachrichten-Schleifen aus; es ist rein für die Erzeugung und Auflösung der Backend-Instanz zuständig.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellt Erzeugungs- und Auflösungsdienste für die übergeordneten Windowing- und Orchestrierungs-Subsysteme der Engine bereit.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Die Kapselung aller zur Backend-Erzeugung benötigten Runtime-Abhängigkeiten innerhalb des WindowBackendContext.
        
    * Die Abbildung von abstrakten `WindowBackendSettings` auf konkrete `IWindowBackend`-Implementierungen (`WindowBackendResolver`).
        
    * Bereitstellung der Erzeugungs-Factory für den Resolver (`WindowBackendServices`).
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die eigentliche Fenster-Implementierung, Event-Schleifen oder Rendering-Logik.
        
    * Das Laden oder Validieren der Konfigurationsinhalte selbst.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `WindowConfig`
        
    * `RendererConfig`
        
    * `GraphicsBackendSettings`
        
    * `WindowBackendSettings`
        
* **Output**:
    
    * `IWindowBackendResolver` (aus `WindowBackendServices.CreateResolver`)
        
    * `IWindowBackend` (aus `WindowBackendResolver.Resolve`)
        
* **Datenfluss**: Konfigurations- und Einstellungs-Objekte fließen beim Aufruf von `CreateResolver` hinein, werden im `WindowBackendContext` gehalten und vom `WindowBackendResolver` zur Auswertung und Parametrisierung des neu zu erstellenden `IWindowBackend` verwendet.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Nicht explizit für Thread-Sicherheit ausgelegt. Es wird davon ausgegangen, dass die Auflösung sequentiell während der Initialisierungs- bzw. Aktivierungsphase der Engine auf dem Haupt-/Setup-Thread erfolgt.
    

### ❓ Hat es besondere Performance Regeln?

* Die Backend-Auflösung erfolgt ausschließlich einmalig während der Engine-Initialisierung. Die dabei entstehenden Allokationen beschränken sich auf den WindowBackendContext, den WindowBackendResolver sowie die konkrete Backend-Instanz und spielen daher für die Laufzeitleistung keine relevante Rolle.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Gültige Instanzen aller Konfigurationsklassen (`WindowConfig`, `RendererConfig`, `GraphicsBackendSettings`) sowie der Einstellungsklasse (`WindowBackendSettings`) müssen vorhanden und übergeben werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Bei erfolgreichem Abschluss von Resolve() wird eine konkrete IWindowBackend-Instanz zurückgegeben, deren Konstruktor sämtliche erforderlichen Runtime-Abhängigkeiten erhalten hat.
    
* **Invariante**: Ein nicht unterstützter Typ von `WindowBackendSettings` führt immer zu einer definierten `NotSupportedException`.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Nicht relevant. Das Subsystem durchläuft selbst keine eigenen Orchestrator- oder Lifecycle-Phasen. Es wird typischerweise während der Initialisierungs- oder Aktivierungsphase der Engine aufgerufen, um Komponenten bereitzustellen.
    

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

* **Datenfluss der Auflösung**:
    

[Configs & Settings] ➔ WindowBackendServices.CreateResolver ➔ [WindowBackendContext + WindowBackendResolver] ➔ Resolver.Resolve(Settings, Config) ➔ [IWindowBackend (z. B. SilkNetWindowBackend)]

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Services[WindowBackendServices] .->|implementiert| IServices[IWindowBackendServices]
    Resolver[WindowBackendResolver] .->|implementiert| IResolver[IWindowBackendResolver]
    
    Services -->|erzeugt| Context[WindowBackendContext]
    Services -->|erzeugt| Resolver
    
    Resolver -->|liest Daten aus| Context
    
    Context -->|hält| WinConfig[WindowConfig]
    Context -->|hält| RenConfig[RendererConfig]
    Context -->|hält| GfxSettings[GraphicsBackendSettings]
    
    Resolver -->|wertet aus| Settings[WindowBackendSettings]
    Resolver -->|erzeugt| SilkNet[SilkNetWindowBackend]
```

* **Interfaces**:
    
    * `IWindowBackendServices`
        
    * `IWindowBackendResolver`
        
    * `IWindowBackend`
        
* **Klassen / Types**:
    
    * `WindowBackendServices`
        
    * `WindowBackendResolver`
        
    * `WindowBackendContext`
        
    * `WindowConfig`
        
    * `RendererConfig`
        
    * `GraphicsBackendSettings`
        
    * `WindowBackendSettings`
        
    * `SilkNetWindowSettings`
        
    * `SilkNetWindowBackend`
        

---
