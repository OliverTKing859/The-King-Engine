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
    
* **`SilkNetWindowMappingExtensions`**: Bietet High-Performance-Konvertierungserweiterungen zwischen den internen Math-Typen (`Vec2D<T>`) und den Silk.NET-Vektortypen (`Vector2D<T>`).
    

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

### ❓ Warum wurde diese Architektur entschieden?

* **Kapselung & Boundary Neutrality**: Die Konvertierung von Vektoren und das Auslesen nativer Handles sind strikt auf den `SilkNet`-Namespace beschränkt, damit keine Abhängigkeiten von Silk.NET in den Core- oder Abstractions-Layer sickern.
    
* **Entkopplung der Grafik-Backends**: `INativeWindowHandle` erlaubt backend-unabhängigen Komponenten den Zugriff auf native Fenster-Handles, ohne von Silk.NET abhängig zu sein.
    

### ❓ Fehlerverhalten?

* **`SilkNetWindowDevice` Konstruktor**:
    
    * Überprüft `GraphicsBackendSettings`. Übergibt der Aufrufer einen ununterstützten Typ (weder `OpenGLSettings` noch `VulkanSettings`), wird ein Fehler über den `ILogger` protokolliert und eine `ArgumentException` geworfen.
        
* **`GetNativeHandle()`**:
    
    * Wenn `window.Native` `null` ist (Aufruf vor Initialisierung bzw. vor dem `Load`-Event), wird ein Fehler geloggt und eine `InvalidOperationException` geworfen.
        
* **`Center()`**:
    
    * Wenn kein Monitor gefunden wird (`window.Monitor` ist `null`), wird eine Warnung geloggt und die Funktion bricht ohne Exception ab.
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`SilkNetWindowDevice` instanziiert intern über `Silk.NET.Windowing.Window.Create(options)` ein Silk.NET-Fenster, basierend auf den übergebenen `WindowConfig`-, `RendererConfig`- und `GraphicsBackendSettings`-Objekten. Die Events von Silk.NET (`Load`, `Update`, `Render`, `Closing`, `Resize`) werden direkt auf die eigenen Events geforwardet.

### ❓ Welche Prozesse führt sie aus?

1. **Konfiguration & Instanziierung**: Mappt Engine-Grafikeinstellungen (OpenGL Core Profile/Debug, Vulkan Versionen) auf Silk.NET `GraphicsAPI`-Objekte und erstellt das Fenster.
    
2. **Event-Forwarding**: Reicht native Silk.NET-Lifecycle-Events an Engine-Delegates weiter.
    
3. **Zentrierung (`Center`)**: Berechnet aus Monitor-Bounds und Fenstergröße die zentrierte Position und wendet diese an.
    
4. **Native Handle Adapter Creation (`GetNativeHandle`)**: Kapselt die native Silk.NET `INativeWindow`-Instanz in eine `SilkNetNativeWindowHandle`-Klasse.
    
5. **Input-Kontext-Erstellung (`CreateInput`)**: Kapselt Silk.NET `IInputContext` in eine `SilkNetWindowInputContext`-Instanz.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie fungiert als Adapter- und Brückenkomponente zwischen Silk.NET und dem Windowing-Abstraktionslayer der Engine.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Verwalten des OS-Fensterlebenszyklus.
        
    * Bereitstellung von Input-Kontexten und nativen Handles.
        
    * Transformation der Engine-Grafik-Backend-Konfigurationen in Silk.NET GraphicsAPI-Konfigurationen.
        
    * Konvertierung von Engine-Vektoren (`Vec2D<int>`) zu Silk.NET-Vektoren (`Vector2D<int>`) und umgekehrt.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Direct Loop Execution Management des Gesamtsystems.
        
    * Eingabeverarbeitung oder Event-Dispatching auf High-Level-Ebene (reine Weitergabe des Kontextes).
        
    * Konkrete Rendering-Befehlsausführung.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `WindowConfig`, `RendererConfig`, `GraphicsBackendSettings`, `ILogger` bei Konstruktion.
        
    * Frame-Delta-Zeiten (`double`) von Silk.NET-Update/Render-Events.
        
    * Native Silk.NET `Vector2D<int>` bei Resize-Events.
        
* **Output**:
    
    * `INativeWindowHandle` via `GetNativeHandle()`.
        
    * `IWindowInputContext` via `CreateInput()`.
        
    * `Vec2D<int>` über `Size` Property und `OnResize` Event.
          
    * Engine-Lifecycle-Events (Loaded, Updated, Rendered, OnResize und OnClose).
        
* **Datenfluss**: Grafikeinstellungen und Konfigurationen fließen hinein, Silk.NET verarbeitet die OS-Fenstersignale, und `SilkNetWindowDevice` gibt abstrakte Events, Handles und Dimensionen an die Engine weiter.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Main Thread Only**: Sämtliche Fenstererstellungen, Pump-Executions, Zentrierungen und Render-Aufrufe müssen explizit auf dem Hauptausführungsthread stattfinden.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* `GetNativeHandle()` darf erst aufgerufen werden, nachdem das Fenster vollständig initialisiert wurde (d. h. nachdem das `Loaded`-Event ausgelöst wurde).
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Invarianten**:
    
    * Nicht verfügbare plattformspezifische Handles liefern den von der jeweiligen Implementierung vorgesehenen leeren Wert (`null` oder `0`).
        

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

`SilkNetWindowDevice` verknüpft native Silk.NET Lifecycle-Phasen mit den Engine-Events:

1. **Initialization**: Fenstererzeugung im Konstruktor.
    
2. **`Loaded`**: Native Ressourcen wurden geladen.
    
3. **`Updated`**: Frame-Delta Update-Schritt.
    
4. **`Rendered`**: Rendering-Pass.
    
5. **`OnResize`**: Bei Boundary-Änderungen.
    
6. **`OnClose`**: Beendigung des Fensterlebenszyklus.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie leitet die nativen OS/Silk.NET-Signale als Engine-Events weiter, um der Engine die zeitliche Steuerung von Update-, Render- und Aufräumarbeiten zu ermöglichen.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den Daten- und Eventfluss vom Erstellen des Fensters bis zur Weitergabe der nativen Kontexte:

```

[WindowConfig / Settings] ➔ [SilkNetWindowDevice] ➔ (Creates Native Silk Window)

│

┌────────────────────────────┼────────────────────────────┐

▼ ▼ ▼

[Engine Events] [SilkNetNativeWindowHandle] [SilkNetWindowInputContext]

(Loaded, Updated, etc.) (Exposes HWND/XWindow/etc.) (Exposes IInputContext)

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
