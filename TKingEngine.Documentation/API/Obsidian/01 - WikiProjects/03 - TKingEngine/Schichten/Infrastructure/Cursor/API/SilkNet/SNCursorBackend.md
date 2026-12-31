---
Datum: 31.07.2026
Siehe auch:
  - "[[CursorBackend]]"
  - "[[SNCursorConverter]]"
  - "[[SNCursorDevice]]"
Tags:
  - Documentation
  - Infrastructure
  - Cursor
  - Backend
---

# 🛠️ Silk-Net-Cursor-Backend

Die Klasse `SilkNetCursorBackend` ist eine konkrete Implementierung der Schnittstelle `ICursorBackend` für die Silk.NET-Bibliothek und stellt eine verzögerte (lazy) Initialisierung des Hardware-Cursor-Geräts (`ICursorDevice`) bereit.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespace**:
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Infrastructure.Cursor.Backend`
        
    * **Implementierung**: `TKingEngine.Infrastructure.Cursor.API.SilkNet`
        

### ❓ Warum existiert diese Klasse?

Die Klasse kapselt die Erstellung und Bereitstellung einer plattformspezifischen `ICursorDevice`-Implementierung. Sie verzögert die Erstellung der `ICursorDevice`-Instanz bis zum ersten Zugriff auf die `Device`-Eigenschaft, damit das Fenster und dessen Input-Kontext vor der Bindung der Hardware vollständig geöffnet und aktiv sind.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `ICursorBackend` – *Schnittstelle für den Infrastruktur-Cursor-Backend-Zugriff.*
          
    * `CursorBackendContext` - *Trägt sämtliche Laufzeitabhängigkeiten für die Backend-Erzeugung.*
        
* **Klasseneigenschaften**:
    
    * `internal`
        
    * `sealed` (Kann nicht vererbt werden).
        

#### **Schnittstellen-Dokumentationen**

##### `ICursorBackend`

Vertrag für Infrastruktur-Layer Cursor-Backends, der den Zugriff auf ein `ICursorDevice` bereitstellt. Dient als Transportschicht für plattformspezifische Cursor-Implementierungen.

```csharp
public interface ICursorBackend
{
    ICursorDevice Device { get; }
}
````

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur wurde gewählt, um eine klare Trennung zwischen dem abstrakten Cursor-System und den konkreten Plattform-Implementierungen (z. B. Silk.NET) zu gewähren.

**Gründe für das Design:**

* **Verzögerte Initialisierung (Lazy Initialization):** Erlaubt es, Abhängigkeiten wie `InputContext` und `DeltaControl` im Voraus zu übergeben, während der Zugriff auf native Mausobjekte erst erfolgt, wenn das Fenster tatsächlich bereit ist.
    
* **Abstraktion:** Verhindert direkte Kopplungen zwischen der Engine-Logik und nativen Frameworks.
    

### ❓ Fehlerverhalten?

* Wenn `silkContext.Native.Mice.Count` kleiner oder gleich `0` ist, wird der `mouse`-Parameter als `null` an das `SilkNetCursorDevice` übergeben.
    
* Exceptions bei der Erstellung oder beim Casting von `context.InputContext` zu `SilkNetWindowInputContext` werden nicht intern gefangen, sondern an den Aufrufer weitergegeben.
    

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Beim Aufruf der Eigenschaft `Device` prüft die Klasse, ob bereits eine Instanz von `ICursorDevice` (`device`) existiert. Ist dies nicht der Fall, wird aus dem übergebenen `CursorBackendContext` der `SilkNetWindowInputContext` ausgelesen und das erste verfügbare Mausgerät (`Mice[0]`) ermittelt. Anschließend wird zusammen mit dem `DeltaControl` eine neue Instanz von `SilkNetCursorDevice` erzeugt, lokal gespeichert und zurückgegeben.

### ❓ Welche Prozesse führt sie aus?

1. **Lazy Evaluation der Eigenschaft `Device`**:
    
    * Liest `context.InputContext` aus und castet ihn zu `SilkNetWindowInputContext`.
        
    * Prüft das Vorhandensein von nativen Mauseingaben (`Mice`).
        
    * Extrahiert die `DeltaControl`-Instanz aus dem `context`.
        
    * Erzeugt ein neues `SilkNetCursorDevice`.
        
    * Prüft, ob bereits eine Device-Instanz existiert.
        
    * Erstellt sie nur beim ersten Zugriff.
        
    * Gibt anschließend immer dieselbe Instanz zurück.
        
* **Was darf sie nicht tätigen?**: Sie darf keine Domänenlogik für die Cursor-Steuerung enthalten oder den Zustand des Cursors direkt verwalten.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie fungiert als Fabrik-/Transportschicht zur Bereitstellung der `ICursorDevice`-Instanz für das übergeordnete System.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Verzögerte Erzeugung und Instanziierung des `SilkNetCursorDevice`.
        
    * Extraktion nativer Mausgeräte aus dem `SilkNetWindowInputContext`.
        
    * Verwaltung der einmalig erzeugten `ICursorDevice`-Instanz.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Verwaltung von höherer Cursor-Domänenlogik.
        
    * Verwaltung des Lebenszyklus des Fensters oder des Input-Kontexts.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `CursorBackendContext context` im Konstruktor.
        
* **Output**:
    
    * `ICursorDevice` bei Abruf der Eigenschaft `Device`.
        
* **Datenfluss**: Bei Abruf von `Device` werden der `InputContext` sowie das `DeltaControl` aus dem injizierten `CursorBackendContext` gelesen, um das `SilkNetCursorDevice` zu erstellen.
    

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Nicht thread-sicher. Nicht explizit synchronisiert. Die lazy Instanziierung der Eigenschaft `Device` ist nicht für den nebenläufigen Zugriff abgesichert.
    

### ❓ Hat es besondere Performance Regeln?

Die Hardwareinstanz wird erst bei der ersten Verwendung erzeugt. Dadurch entstehen während des Engine-Starts keine unnötigen Initialisierungskosten.

### ❓ Gibt es bestimmte Vorraussetzungen?

* `context.InputContext` muss zu `SilkNetWindowInputContext` gecastet werden können.
    
* Das Fenster und dessen Input-Kontext sollten zum Zeitpunkt des Zugriffs auf die `Device`-Eigenschaft initialisiert sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Sobald die `Device`-Eigenschaft einmalig aufgerufen wurde, wird dieselbe `ICursorDevice`-Instanz bei nachfolgenden Aufrufen wiederverwendet (Caching der Instanz).
    

## 🩷 Cycle

Nicht relevant.

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den Daten- und Erzeugungsfluss beim Zugriff auf die `Device`-Eigenschaft.

```
Device Property
      │
      ▼
Device vorhanden?
   │         │
  Ja        Nein
   │         │
   │    SilkNetCursorDevice erzeugen
   │         │
   └─────────┘
         │
         ▼
ICursorDevice zurückgeben
```

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
graph TD
    ICursorBackend .-> SilkNetCursorBackend
    SilkNetCursorBackend -->|nutzt| CursorBackendContext
    SilkNetCursorBackend -->|erzeugt| SilkNetCursorDevice
    SilkNetCursorDevice .-> ICursorDevice
    SilkNetCursorContext .-> FUTURE
```

* **Interfaces**:
    
    * `ICursorBackend`
        
    * `ICursorDevice`
        
* **Klassen**:
    
    * `CursorBackendContext`
        
    * `SilkNetCursorDevice`
        
    * `SilkNetWindowInputContext`
        
    * `SilkNetCursorContext`
        

---
