---
Datum: 31.07.2026
Siehe auch:
  - "[[WindowBackend]]"
  - "[[SNWindowBackend]]"
Tags:
  - Documentation
  - Infrastructure
  - Window
---

# 🪟 Silk.NET Windowing API Infrastructure

Die bereitgestellten Klassen bilden das native Windowing-Subsystem auf Basis von Silk.NET innerhalb der `TKingEngine.Infrastructure.Windowing.API.SilkNet`-Architekturschicht. Sie stellen die konkrete Anbindung von Desktop-Fenstern, Eingabekontexten, plattformspezifischen Handles und Vektor-Mappings für die Engine bereit.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespace**:
    
    * **Implementierungen**:
        
        * `TKingEngine.Infrastructure.Windowing.API.SilkNet.Window`
            
        * `TKingEngine.Infrastructure.Windowing.API.SilkNet.NativeHandle`
            
        * `TKingEngine.Infrastructure.Windowing.API.SilkNet.InputContext`
            
        * `TKingEngine.Infrastructure.Windowing.API.SilkNet.Helpers`
            
    * **Schnittstellen / Abstraktionen**:
        
        * `TKingEngine.Abstractions.Module.Window.Handle`
            
        * `TKingEngine.Abstractions.Module.Window.InputContext`
            
        * `TKingEngine.Abstractions.Module.Window.API`
            

### ❓ Warum existiert diese Klasse?

* **`SilkNetWindowDevice`**: Dient als konkrete Implementierung des `IWindow`-Vertrags, um OS-Desktop-Fensterlebenszyklen, Graphics-API-Bindings (OpenGL/Vulkan) sowie Input-Kontext-Erstellungen über Silk.NET zu kapseln.
    
* **`SilkNetNativeWindowHandle`**: Fungiert als isolierter Low-Level-Adapter, um plattformspezifische Fenster-Handles (`HWND`, `XWindow`, `WaylandSurface`, `NSWindow`) aus Silk.NET auszulesen und backend-agnostisch bereitzustellen.
    
* **`SilkNetWindowInputContext`**: Adapter zur Bereitstellung des nativen `IInputContext` von Silk.NET für das Engine-Eingabesystem.
    
* **`SilkNetWindowMappingExtensions`**: Bietet High-Performance-Konvertierungserweiterungen zwischen den internen Math-Typen (`Vec2I<T>`) und den Silk.NET-Vektortypen (`Vector2D<T>`).
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `SilkNetWindowDevice` implementiert von `TKingEngine.Abstractions.Module.Window.API.IWindow`.
        
    * `SilkNetNativeWindowHandle` implementiert `INativeWindowHandle`.
        
    * `SilkNetWindowInputContext` implementiert `IWindowInputContext`.
        

* **Klasseneigenschaften**:
    
    * `SilkNetWindowDevice`: `sealed`
        
    * `SilkNetNativeWindowHandle`: `sealed internal`
        
    * `SilkNetWindowInputContext`: `sealed internal`
        
    * `SilkNetWindowMappingExtensions`: `static internal`
        

#### **Schnittstellen-Dokumentation**

##### `INativeWindowHandle`
Definiert den Vertrag zum Auslesen nativer OS-Fenster-Handles.

* **Properties**:
    
    * `nint? Hwnd { get; }` – Win32 Window Handle.
        
    * `nint? HInstance { get; }` – Win32 Module Instance Handle.
        
    * `nint? Display { get; }` – X11 Display Connection Pointer.
        
    * `nint? XWindow { get; }` – X11 Window Identifier.
        
    * `nint? WaylandDisplay { get; }` – Wayland Display Connection Pointer.
        
    * `nint? WaylandSurface { get; }` – Wayland Surface Pointer.
        
    * `nint? NSWindow { get; }` – Cocoa NSWindow Pointer.
        

##### `IWindowInputContext`

Marker-/Bridge-Schnittstelle zur Anbindung von Fenster-Eingabekontexten an die Engine.

Der Input-Kontext wird vom `IWindow` bereitgestellt und über `GetInput()` abgerufen. Die konkrete Erstellung und Verwaltung des zugrunde liegenden Silk.NET `IInputContext` bleibt vollständig innerhalb der Windowing-Infrastruktur.

### ❓ Warum wurde diese Architektur entschieden?

* **Kapselung & Boundary Neutrality**: Die Konvertierung von Vektoren und das Auslesen nativer Handles sind strikt auf den `SilkNet`-Namespace beschränkt, damit keine Abhängigkeiten von Silk.NET in den Core- oder Abstractions-Layer sickern.
    
* **Window-owned Input Context**: Der Input-Kontext gehört zum Lebenszyklus des Fensters und wird deshalb vom `IWindow` bereitgestellt. Andere Module müssen den nativen Input-Kontext nicht selbst erzeugen.
    
* **Get-orientierte API**: Höhere Module greifen ausschließlich über `IWindow.GetInput()` auf den bereits erzeugten Input-Kontext zu. Dadurch wird verhindert, dass mehrere Systeme unabhängig voneinander eigene Input-Kontexte für dasselbe Fenster erzeugen.
    
* **Lifecycle-Synchronisation**: Da Silk.NET den Input-Kontext erst nach Initialisierung des nativen Fensters erstellen kann, wird die Erstellung an das `Load`-Event des Fensters gebunden.
    
* **Entkopplung der Grafik-Backends**: `INativeWindowHandle` erlaubt backend-unabhängigen Komponenten den Zugriff auf native Fenster-Handles, ohne von Silk.NET abhängig zu sein.
    

### ❓ Fehlerverhalten?

* **`SilkNetWindowDevice` Konstruktor**:
    
    * Überprüft `GraphicsBackendSettings`. Übergibt der Aufrufer einen ununterstützten Typ (weder `OpenGLSettings` noch `VulkanSettings`), wird ein Fehler über den `ILogger` protokolliert und eine `ArgumentException` geworfen.
        
* `**OnWindowLoad()**`:
    
    * Erstellt den `SilkNetWindowInputContext` über `window.CreateInput()`.
        
    * Die Erstellung erfolgt erst während des nativen `Load`-Lifecycle-Events, nachdem das Fenster initialisiert wurde.
        
    * Erst nach erfolgreicher Erstellung des Input-Kontexts wird das Engine-`Loaded`-Event ausgelöst.
        
* `**GetInput()**`:
    
    * Gibt den bereits während `OnWindowLoad()` erstellten `IWindowInputContext` zurück.
        
    * Die Methode erzeugt keinen neuen Input-Kontext.
        
* **`GetNativeHandle()`**:
    
    * Wenn `window.Native` `null` ist (Aufruf vor Initialisierung bzw. vor dem `Load`-Event), wird ein Fehler geloggt und eine `InvalidOperationException` geworfen.
        
* **`Center()`**:
    
    * Wenn kein Monitor gefunden wird (`window.Monitor` ist `null`), wird eine Warnung geloggt und die Funktion bricht ohne Exception ab.
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`SilkNetWindowDevice` instanziiert intern über `Silk.NET.Windowing.Window.Create(options)` ein Silk.NET-Fenster, basierend auf den übergebenen `WindowConfig`-, `RendererConfig`- und `GraphicsBackendSettings`-Objekten.

Die nativen Silk.NET-Lifecycle-Events (`Load`, `Update`, `Render`, `Closing`, `Resize`) werden auf die Engine-Events geforwardet.

Der zugehörige Silk.NET-Input-Kontext wird nicht während der Konstruktion erzeugt. Stattdessen wird er während des `Load`-Events über `OnWindowLoad()` erstellt und anschließend über `GetInput()` zur Verfügung gestellt.

Dadurch besitzt das Windowing-Subsystem die Verantwortung über den Lebenszyklus des Input-Kontexts, während andere Module lediglich dessen abstrakten Zugriff verwenden.

### ❓ Welche Prozesse führt sie aus?

1. **Konfiguration & Instanziierung**:
    
    * Mappt Engine-Grafikeinstellungen (OpenGL Core Profile/Debug, Vulkan Versionen) auf Silk.NET `GraphicsAPI`-Objekte.
        
    * Erstellt das native Silk.NET-Fenster.
        
2. **Lifecycle-Verbindung**:
    
    * Registriert `OnWindowLoad()` am nativen Silk.NET `Load`-Event.
        
    * Leitet anschließend das Engine-`Loaded`-Event weiter.
        
    * Leitet `Update`, `Render`, `Resize` und `Closing` ebenfalls an die Engine weiter.
        
3. **Input-Kontext-Erstellung**:
    
    * Erstellt während `OnWindowLoad()` genau einen `SilkNetWindowInputContext`.
        
    * Dieser kapselt den nativen Silk.NET `IInputContext`.
        
    * Der bereits erzeugte Kontext wird intern gespeichert.
        
4. **Input-Kontext-Bereitstellung**:
    
    * `GetInput()` liefert den gespeicherten `IWindowInputContext`.
        
    * Andere Module müssen keinen eigenen Silk.NET-Input-Kontext erzeugen.
        
5. **Zentrierung (**`**Center**`**)**:
    
    * Berechnet aus Monitor-Bounds und Fenster-Größe die zentrierte Position.
        
    * Wendet diese Position auf das native Fenster an.
        
6. **Native Handle Adapter Creation (**`**GetNativeHandle**`**)**:
    
    * Kapselt die native Silk.NET `INativeWindow`-Instanz in eine `SilkNetNativeWindowHandle`-Klasse.
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie fungiert als Adapter- und Brückenkomponente zwischen Silk.NET und dem Windowing-Abstraktionslayer der Engine. Die Erstellung und Lebenszyklusverwaltung des Fenster-Input-Kontexts erfolgt innerhalb des Windowing-Subsystems. Andere Module erhalten ausschließlich über `GetInput()` Zugriff auf diesen Kontext.
      

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Verwalten des OS-Fensterlebenszyklus.
        
    * Erstellen und Verwalten des Fenster-Input-Kontexts.
        
    * Bereitstellung von Input-Kontexten und nativen Handles.
        
    * Bereitstellung nativer Fenster-Handles über `GetNativeHandle()`.
        
    * Transformation der Engine-Grafik-Backend-Konfigurationen in Silk.NET GraphicsAPI-Konfigurationen.
        
    * Konvertierung der Engine-Vektoren zu Silk.NET-Vektoren und umgekehrt.
        
    * Weiterleitung der nativen Silk.NET-Lifecycle-Events.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Direct Loop Execution Management des Gesamtsystems.
        
    * Eingabeverarbeitung oder Event-Dispatching auf High-Level-Ebene (reine Weitergabe des Kontextes).
        
    * Verwaltung einzelner Tastatur-, Maus- oder Gamepad-Geräte.
        
    * Konkrete Rendering-Befehlsausführung.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `WindowConfig`, `RendererConfig`, `GraphicsBackendSettings`, `ILogger` bei Konstruktion.
        
    * Frame-Delta-Zeiten (`double`) von Silk.NET-Update/Render-Events.
        
    * Native Silk.NET `Vector2D<int>` bei Resize-Events.
        
    * Silk.NET `IInputContext` wird intern während der Window-Load-Phase erzeugt.
        
* **Output**:
    
    * `INativeWindowHandle` via `GetNativeHandle()`.
        
    * `IWindowInputContext` via `CreateInput()`.
        
    * `Vec2I<int>` über `Size` Property und `OnResize` Event.
          
    * Engine-Lifecycle-Events (Loaded, Updated, Rendered, OnResize und OnClose).
        
* **Datenfluss**: Grafikeinstellungen und Window-Konfigurationen fließen in `SilkNetWindowDevice`. Silk.NET erzeugt und initialisiert das native Fenster. Nach dem `Load`-Event wird der zugehörige Input-Kontext erzeugt und intern gespeichert. Andere Engine-Module greifen anschließend über `GetInput()` auf diesen gemeinsamen Kontext zu.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Main Thread Only**: Sämtliche Fenstererstellungen, Pump-Executions, Zentrierungen und Render-Aufrufe müssen explizit auf dem Hauptausführungsthread stattfinden.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* `GetNativeHandle()` darf erst aufgerufen werden, nachdem das Fenster vollständig initialisiert wurde, d. h. nachdem das `Loaded`-Event ausgelöst wurde.
    
* `GetInput()` darf erst nach erfolgreicher Ausführung von `OnWindowLoad()` verwendet werden.
    
* Der Input-Kontext wird vom `SilkNetWindowDevice` einmalig während der Window-Load-Phase erzeugt.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**:
    
    * Das Fenster besitzt genau einen zugehörigen Input-Kontext.
          
    * Der Input-Kontext wird vor dem Engine-`Loaded`-Event erstellt.
          
* **Invarianten**:
    
    * `GetInput()` erzeugt keinen neuen Kontext, sondern liefert die bereits initialisierte Instanz zurück.
        
    * Nicht verfügbare plattformspezifische Handles liefern den von der jeweiligen Implementierung vorgesehenen leeren Wert (`null` oder `0`).
        

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

`SilkNetWindowDevice` verknüpft native Silk.NET Lifecycle-Phasen mit den Engine-Events:

1. **Initialization**:
    
    * Konfiguration des Fensters.
        
    * Erstellung des nativen Silk.NET-Fensters.
        
    * Registrierung der Lifecycle-Callbacks.
        
2. **`Loaded`**:
    
    * Silk.NET initialisiert das native Fenster.
        
    * `OnWindowLoad()` wird ausgeführt.
        
    * Der Silk.NET `IInputContext` wird erstellt.
        
    * `SilkNetWindowInputContext` wird gespeichert.
        
    * Anschließend wird das Engine-`Loaded`-Event ausgelöst.
        
3. `**GetInput()**`
   
    * Engine-Module können den bereits initialisierten Input-Kontext über die `IWindow`-Abstraktion beziehen.
          
4. **`Updated`**:
    
    * Frame-Delta Update-Schritt.
        
5. **`Rendered`**:
    
    * Rendering-Pass.
        
6. **`OnResize`**:
    
    * Weiterleitung von Fenstergrößenänderungen.
        
7. **`OnClose`**:
       
    * Beendigung des Fensterlebenszyklus.
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie leitet die nativen OS/Silk.NET-Signale als Engine-Events weiter, um der Engine die zeitliche Steuerung von Update-, Render- und Aufräumarbeiten zu ermöglichen.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den Daten- und Eventfluss vom Erstellen des Fensters bis zur Weitergabe der nativen Kontexte:

```mermaid
graph TD

Config["WindowConfig / Settings"]
    --> Device["SilkNetWindowDevice"]
    
Device
    -->|creates| NativeWindow["Silk.NET Native Window"]
    
NativeWindow
    -->|Load| OnLoad["OnWindowLoad"]
    
OnLoad
    -->|CreateInput| InputContext["SilkNetWindowInputContext"]
    
InputContext
    -->|stored| Device
    
Device
    --> Events["Engine Events<br/>Loaded / Updated / Rendered / Resize / Close"]

Device
    -->|GetInput| WindowInput["IWindowInputContext"]
    
WindowInput
    --> InputModule["InputModule / CursorModule"]
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Config[WindowConfig / RendererConfig / GraphicsBackendSettings] -->|Konstruktor-Input| Device[SilkNetWindowDevice]
    Logger[ILogger] -->|Logging| Device
    
    Device ==>|Erbt von| EngineWindow[IWindow]
    Device -->|Erstellt| NativeHandle[SilkNetNativeWindowHandle]
    Device -->|Erstellt| InputContext[SilkNetWindowInputContext]
    Device ..->|Nutzt Extension| Mapping[SilkNetWindowMappingExtensions]
    
    NativeHandle .->|Implementiert| INativeHandleContract[INativeWindowHandle]
    InputContext .->|Implementiert| IInputContextContract[IWindowInputContext]
```

* **Klassen**:
    
    * `SilkNetWindowDevice`
        
    * `SilkNetNativeWindowHandle`
        
    * `SilkNetWindowInputContext`
        
    * `SilkNetWindowMappingExtensions`
        
* **Interfaces**:
    
    * `TKingEngine.Abstractions.Module.Window.API.IWindow`
        
    * `INativeWindowHandle`
        
    * `IWindowInputContext`
          

---
