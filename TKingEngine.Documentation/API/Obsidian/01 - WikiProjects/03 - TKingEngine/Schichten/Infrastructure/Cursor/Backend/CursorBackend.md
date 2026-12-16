---
Datum: 31.07.2026
Siehe auch:
  - "[[SNCursorBackend]]"
  - "[[SNCursorConverter]]"
  - "[[SNCursorDevice]]"
Tags:
  - Documentation
  - Infrastructure
  - Cursor
  - Backend
  - Resolver
---

# 🛠️ Cursor-Backend-Subsystem

> **Historischer Architekturstand:** Die aktiven Cursor-Backend-Contracts liegen unter `TKingEngine.Infrastructure/Cursor/Backend`. Root übergibt `CursorSettings.Provider`; konkrete Provider-Typen verbleiben in Infrastructure.

Das Cursor-Backend-Subsystem bildet die Infrastruktur-Schicht zur Auflösung, Erzeugung und Abhängigkeitsverwaltung von plattformspezifischen Cursor-Backend-Instanzen basierend auf abstrakten Konfigurationseinstellungen.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure` / `Abstractions`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Infrastructure.Cursor.Backend`
        
    * **Implementierung**: `TKingEngine.Infrastructure.Cursor.Backend`
        

### ❓ Warum existiert diese Klasse?

Das Subsystem existiert, um eine saubere Entkopplung zwischen abstrakten Cursor-Einstellungen (`CursorBackendSettings`) und den konkreten plattform- bzw. grafikbibliotheksspezifischen Implementierungen (wie z. B. `SilkNetCursorBackend`) zu gewährleisten. Das Subsystem bündelt die benötigten Laufzeitabhängigkeiten und stellt sie den Backends zur Verfügung. Die tatsächliche Verwendung einzelner Abhängigkeiten kann dabei von den jeweiligen Backend-Implementierungen verzögert erfolgen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `ICursorBackendServices` – *Schnittstelle für den Fabrik-Dienst zur Erstellung des Resolvers.*
        
    * `ICursorBackendResolver` – *Schnittstelle zur Auflösung von Backend-Instanzen anhand von Einstellungen.*
        
    * `ICursorBackend` – *Ziel-Schnittstelle der erzeugten Backend-Instanzen.*
        
    * `IWindowInputContext` – *Nativer Fenster-Eingabekontext.*
        
    * `IInput` – *Steuerung für Input-Delta-Resets.*
        
* **Klasseneigenschaften**:
    
    * `CursorBackendServices`: `sealed` (Kann nicht vererbt werden).
        
    * `CursorBackendResolver`: `sealed` (Kann nicht vererbt werden).
        
    * `CursorBackendContext`: `sealed` (Kann nicht vererbt werden).
        

#### **Schnittstellen-Dokumentationen**

##### `ICursorBackendServices`
Definiert den Einstiegspunkt zur Erstellung von `ICursorBackendResolver`-Instanzen.

##### `ICursorBackendResolver`
Definiert die Methode `Resolve(CursorBackendSettings settings)`, die abstrakte Einstellungen in konkrete `ICursorBackend`-Objekte auflöst.

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur wurde gewählt, um das Open/Closed-Prinzip einzuhalten und eine verzögerte Abhängigkeitsauflösung (*Runtime Context Injection*) zu ermöglichen.

* **Kapselung & Sicherheit:** Das Modul muss nicht direkt wissen, wie ein konkretes Backend instanziiert wird oder welche nativen Handles dafür nötig sind.
    
* **Erweiterbarkeit:** Neue Backends (z. B. für GLFW oder SDL) können durch Hinzufügen eines entsprechenden Einstellungs-Typen und Resolver-Mappings erweitert werden.
    
* **Verzögerte Auflösung:** Durch den `CursorBackendContext` wird garantiert, dass Fenstersysteme und Eingabesysteme bereitstehen, bevor das Backend sie verwendet.
    

### ❓ Fehlerverhalten?

Wenn an `CursorBackendResolver.Resolve` ein Typ von `CursorBackendSettings` übergeben wird, der nicht unterstützt oder gemappt ist, tritt ein Fehler auf.

* **Ablauf bei Fehlern**:
    
    1. Der Resolver erfasst den Fehlerfall intern.
        
    2. Es wird eine `NotSupportedException` mit genauer Angabe des nicht unterstützten Einstellungs-Typen ausgelöst.
        
    3. Die Exception wird unbehandelt an den Aufrufer weitergegeben.
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Der Prozess verläuft über zwei Hauptschritte:

1. `CursorBackendServices` nimmt die Abhängigkeiten (`IWindowInputContext`, `IInput`) entgegen, verpackt sie in ein `CursorBackendContext`-Objekt und erzeugt den `CursorBackendResolver`.
    
2. Der `CursorBackendResolver` prüft per Pattern Matching den Typ der übergebenen `CursorBackendSettings` und instanziiert das dazugehörige `ICursorBackend` (z. B. `SilkNetCursorBackend`), wobei der `CursorBackendContext` weitergereicht wird.Resolve
    
    * prüft den konkreten Settings-Typ
        
    * erstellt die passende Backendimplementierung
        
    * injiziert den `CursorBackendContext`
        
    * gibt das Backend zurück
        

### ❓ Welche Prozesse führt sie aus?

1. **CreateResolver:** Nimmt `IWindowInputContext` und `IInput` entgegen, erzeugt den `CursorBackendContext` und gibt einen neuen `CursorBackendResolver` zurück.
    
2. **Resolve:** Evaluierte den konkreten Typ von `CursorBackendSettings` über einen Switch-Ausdruck und erzeugt die passende `ICursorBackend`-Instanz.
    
* **Was darf sie nicht tätigen?**: Das Subsystem darf keine direkte Eingabeverarbeitung oder Fenstererstellung durchführen; es ist rein für die Erzeugung und Verknüpfung der Objekte zuständig.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellt Bereitstellungs- und Fabrik-Dienste für das übergeordnete Cursor- und Eingabesystem der Engine bereit.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Bündelung der Laufzeitabhängigkeiten.
        
    * Übergabe des CursorBackendContext.
          
    * Bündelung der Laufzeitabhängigkeiten.
          
    * Die korrekte Zuordnung von Konfigurationsdaten zu Backend-Implementierungen.
        
    * Das Auslösen einer expliziten Exception bei nicht unterstützten Backend-Konfigurationen.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die Ausführung oder Lebenszyklus-Verwaltung der nativen Fenster- und Input-Ereignisse.
        
    * Die konkrete Rendering- oder Update-Logik des Cursors im jeweiligen Backend.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `IWindowInputContext`
        
    * `IInput`
        
    * `CursorBackendSettings` (z. B. `SilkNetCursorSettings`)
        
* **Output**:
    
    * `ICursorBackendResolver` (aus `CreateResolver`)
        
    * `ICursorBackend` (aus `Resolve`)
        
* **Datenfluss**: Die Eingabe- und Fensterkontexte werden beim Aufruf von `CreateResolver` hineingereicht, im `CursorBackendContext` gebündelt und beim `Resolve`-Aufruf in die neu erzeugte `ICursorBackend`-Instanz injiziert.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Nicht thread-sicher. Nicht explizit im Quellcode als thread-sicher gekennzeichnet.
    

### ❓ Hat es besondere Performance Regeln?

Die Context-Erstellung erfolgt einmalig. Backendinstanzen werden nur bei Bedarf erzeugt. Zusätzliche Laufzeitkosten entstehen ausschließlich während der Initialisierung.

### ❓ Gibt es bestimmte Vorraussetzungen?

* Beim Aufruf von `CreateResolver` müssen gültige Instanzen von `IWindowInputContext` und `IInput` bereitgestellt werden.
    
* Die an `Resolve` übergebene `CursorBackendSettings`-Instanz muss einem im Resolver unterstützen Typen entsprechen.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Solange eine unterstützte Einstellung übergeben wird, wird eine vollständig konfigurierte und einsatzbereite `ICursorBackend`-Instanz zurückgegeben.
    

---

## 🩷 Cycle

Nicht relevant. Die Klassen führen keine direkten Orchestrator- oder Lifecycle-Phasen aus, sondern werden innerhalb der Erstellungs- und Aktivierungsphase anderer Engine-Module verwendet.

---

## 🐍 Pipeline

Nicht relevant.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Services[CursorBackendServices] .->|implements| IServices[ICursorBackendServices]
    Resolver[CursorBackendResolver] .->|implements| IResolver[ICursorBackendResolver]
    
    Services -->|creates| Context[CursorBackendContext]
    Services -->|instantiates| Resolver
    
    Resolver -->|uses| Context
    Resolver -->|reads| Settings[CursorBackendSettings]
    Resolver -->|creates| SilkBackend[SilkNetCursorBackend]
    
    SilkBackend .->|implements| ICursorBackend[ICursorBackend]
    Context -->|holds| WindowCtx[IWindowInputContext]
    Context -->|holds| InputDelta[IInput]

```

* **Interfaces**:
    
    * `ICursorBackendServices`
        
    * `ICursorBackendResolver`
        
    * `ICursorBackend`
        
    * `IWindowInputContext`
        
    * `IInput`
        
* **Klassen / Strukturen**:
    
    * `CursorBackendServices`
        
    * `CursorBackendResolver`
        
    * `CursorBackendContext`
        
    * `CursorBackendSettings`
        
    * `SilkNetCursorSettings`
        
    * `SilkNetCursorBackend`
        

---
