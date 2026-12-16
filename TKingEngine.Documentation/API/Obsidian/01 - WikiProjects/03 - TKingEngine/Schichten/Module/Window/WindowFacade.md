---
Datum: 30.07.2026
Siehe auch:
  - "[[WindowManager]]"
  - "[[WindowSubsystem]]"
Tags:
  - Documentation
  - Module
  - Window
---

# 🧰 WindowFacade

Die Klasse `WindowFacade` dient als konkrete Fassade (Wrapper), die alle Fensteroperationen der Engine an eine zugrundeliegende Plattform-Fensterinstanz weiterleitet.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Window`
    
* **Namespace**: 
    
    * **Implementierung**: `TKingEngine.Modules.Window.Facade`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als einheitlicher öffentlicher Engine-Wrapper um das aktive `IWindow`-Backend. Sie blendet Backend-Implementierungsdetails aus und legt den Zugriff auf native Plattform-Handles, die Erstellung von Input-Kontexten sowie die Ausführungssteuerung der Hauptschleife offen. Die Klasse enthält bewusst keine eigene Fensterlogik. Sämtliche Aufrufe werden unverändert an die zugrundeliegende `IWindow`-Implementierung delegiert. Dadurch bleibt die öffentliche API stabil, während die eigentliche Plattformimplementierung austauschbar bleibt.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IWindow` – *Schnittstelle für Fensteroperationen, die von der Klasse implementiert und zugleich als Ziel der Delegierung verwendet wird.*
        
    * `INativeWindowHandle` – *Rückgabetyp für plattformspezifische native Fenster-Pointers.*
        
    * `IWindowInputContext` – *Rückgabetyp für den an das Fenster gebundenen Input-Kontext.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        

Zusätzlich hält die Klasse intern eine Referenz auf eine konkrete `IWindow`-Implementierung, an die sämtliche Operationen delegiert werden.

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur als Fassade (Facade) wurde gewählt, um die konkreten Details des zugrundeliegenden Plattform-Fenster-Backends vor dem Rest der Engine zu verbergen und eine einheitliche öffentliche Schnittstelle (`IWindow`) bereitzustellen.

### ❓ Fehlerverhalten?

* `GetNativeHandle()` wirft eine `InvalidOperationException`, wenn die Methode aufgerufen wird, bevor das zugrundeliegende Fenstersystem seine Initialisierung abgeschlossen hat.
    
* Alle Fehler innerhalb anderer Methoden oder Events werden direkt an bzw. von der eingekapselten `IWindow`-Instanz weitergegeben.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die `WindowFacade` hält eine private Referenz auf ein Objekt vom Typ `IWindow` (`private readonly IWindow window`). Sämtliche Eigenschaftszugriffe (`Size`, `IsOpen`), Methodenaufrufe (`GetNativeHandle`, `CreateInput`, `Run`, `Close`, `Center`) und Event-Registrierungen (`Loaded`, `Updated`, `Rendered`, `OnClose`, `OnResize`) werden direkt an dieses gekapselte `window`-Objekt delegiert.

### ❓ Welche Prozesse führt sie aus?

1. **Instanziierung**: Nimmt im Konstruktor ein `IWindow`-Objekt entgegen und speichert dieses intern.
    
2. **Delegierung von Daten & Zustand**: Reicht Anfragen nach Fenstergröße (`Size`) und Zustand (`IsOpen`) an die interne Instanz weiter.
    
3. **Delegierung von Plattformoperationen**:
    
    * `GetNativeHandle()`: Fragt das native Plattform-Handle ab.
        
    * `CreateInput()`: Erstellt einen zugrundeliegenden `IWindowInputContext`.
        
    * `Run()`: Startet die Haupt-Event-Schleife der Plattform (blockierender Aufruf).
        
    * `Close()`: Leitet das Schließen des nativen Fensters ein.
        
    * `Center()`: Zentriert das Fenster auf dem primären Bildschirm.
        
    
4. **Event-Weiterleitung**: Leitet Add- und Remove-Operationen der Events (`Loaded`, `Updated`, `Rendered`, `OnClose`, `OnResize`) an die interne Instanz weiter.
    
* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Delegierungsaufgaben im Namen der übergebenen `IWindow`-Instanz für die Engine aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Kapselung der eigentlichen `IWindow`-Backend-Implementierung.
        
    * Transparente Weiterleitung aller Fensteraufrufe und Events an die `IWindow`-Instanz.
        
    * Bereitstellung einer stabilen öffentlichen API unabhängig vom konkreten Backend.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Eigenständige Zeichnungs- oder Rendering-Logik.
        
    * Direkte Erzeugung nativer Systemfenster ohne zugrundeliegendes `IWindow`.
        
    * Verarbeitungslogik von Input-Daten oder Fenster-Events.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `IWindow window` im Konstruktor.
        
    * Event-Abonnements (`Action`, `Action<double>`, `Action<Vec2D<int>>`).
        
* **Output**:
    
    * `Vec2D<int>` über die Eigenschaft `Size` und das Event `OnResize`.
        
    * `bool` über die Eigenschaft `IsOpen`.
        
    * `INativeWindowHandle` über `GetNativeHandle()`.
        
    * `IWindowInputContext` über `CreateInput()`.
        
* **Datenfluss**: Die `WindowFacade` verändert keine Daten. Sämtliche Methodenaufrufe, Eigenschaften und Eventregistrierungen werden unverändert an die interne `IWindow`-Instanz weitergeleitet. Rückgabewerte und Events werden transparent an den Aufrufer zurückgegeben.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Nicht spezifiziert. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

* Die Klasse erzeugt selbst nahezu keinen Laufzeit-Overhead. Sämtliche Methoden bestehen ausschließlich aus einer direkten Delegierung an die interne `IWindow`-Instanz.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Ein Aufruf von `GetNativeHandle()` setzt voraus, dass das zugrundeliegende Fenstersystem seine Initialisierung vollständig abgeschlossen hat.
    
* Bei der Erzeugung muss eine gültige `IWindow`-Instanz an den Konstruktor übergeben werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Die Fassade verändert weder Parameter noch Rückgabewerte und besitzt keinen eigenen Zustand außer der Referenz auf die gekapselte `IWindow`-Instanz.
    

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
    WindowFacade .->|implements| IWindow
    WindowFacade -->|holds reference| Backend[IWindow Implementation]
    
    Backend --> INativeWindowHandle
    Backend --> IWindowInputContext
    
    Backend --> Loaded
    Backend --> Updated
    Backend --> Rendered
```

* **Interfaces**:
    
    * `IWindow`
        
    * `INativeWindowHandle`
        
    * `IWindowInputContext`
        

* **Types & Data Structures**:
    
    * `Vec2D<int>`
        

---
