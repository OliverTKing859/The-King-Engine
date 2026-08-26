---
Datum: 30.07.2026
Siehe auch:
  - "[[WindowFacade]]"
  - "[[WindowManager]]"
Tags:
  - Documentation
  - Module
  - Window
  - PublicAPI
  - TKE
---

# 🗝️ Unified Window Abstraction (Public API) (`IWindow`)

Die Abstraktionen im Namespace `TKingEngine.Abstractions.Module.Window` bilden den zentralen öffentlichen Vertrag (Public API) für Fenstersteuerungs-, Ausführungs- und Plattformintegrationen innerhalb der TKingEngine.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Abstractions.Module.Window`
    
* **Namespace**: 
    
    * **Schnittstellen**: 
        
        * `TKingEngine.Abstractions.Module.Window.API` (`IWindow`, `IWindowHost`)
            
        * `TKingEngine.Abstractions.Module.Window.Handle` (`INativeWindowHandle`)
            
        * `TKingEngine.Abstractions.Module.Window.InputContext` (`IWindowInputContext`)
            

### ❓ Warum existiert diese Klasse?

Diese Schnittstellen-Gruppe existiert, um eine plattform- und backend-unabhängige Abstraktionsschicht zwischen Betriebssystem-Fenstersystemen, Grafik-Backends (z. B. Vulkan, OpenGL, DirectX) und den internen Engine-Systemen bereitzustellen. Gleichzeitig bilden diese Interfaces den stabilen öffentlichen Vertrag der Engine, sodass Implementierungen jederzeit ausgetauscht werden können, ohne abhängige Module anzupassen. Sie ermöglicht Modulen den Zugriff auf Fenster-Metriken, Ausführungsschleifen und Input-Kontexte, ohne eine direkte Abhängigkeit zu konkreten Fenstersystemen aufzubauen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IWindowHost` – *Grundlegender Vertrag für Fensterdimensionen, Ausführungssteuerung (`Run`, `Close`, `Center`) und Verarbeitungs-Events.*
        
    * `IWindow` – *Erweitert `IWindowHost` um nativer Handle-Zugriff (`GetNativeHandle`) und Input-Kontexterstellung (`CreateInput`).*
        
    * `INativeWindowHandle` – *Stellt plattformspezifische Pointer (Win32, X11, Wayland, Cocoa) für Low-Level-Grafik-Backends bereit.*
        
    * `IWindowInputContext` – *Bridge-Schnittstelle zur Anbindung nativer Hardware-Input-Nachrichten an die Engine-Input-Pipeline.*
        

Typische Implementierungen dieses Vertrags sind beispielsweise `WindowFacade` oder plattformspezifische Fensterklassen.

### ❓ Warum wurde diese Architektur entschieden?

Die Aufteilung in `IWindowHost` und `IWindow` trennt allgemeine Fenster- und Lifecycle-Funktionen von Low-Level-Plattform-Handles. Dadurch können Systeme, die lediglich Lifecycle-Signale benötigen, auf `IWindowHost` zugreifen, während Grafik- und Input-Systeme das erweiterte `IWindow`-Interface nutzen.

### ❓ Fehlerverhalten?

* `IWindow.GetNativeHandle()` - Implementierungen können `InvalidOperationException` werfen, wenn der native Handle vor Abschluss der Fensterinitialisierung angefordert wird.
    
* `INativeWindowHandle` gibt `null` für Pointer-Eigenschaften zurück, die auf dem aktuellen Betriebssystem oder Display-Server nicht verwendet werden.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Als reine Interface-Abstraktionen definieren die Typen Verträge ohne eigenen ausführbaren Code:

* `IWindowHost` definiert den Basiskontrollfluss (`Run`, `Close`, `Center`), Zustandsabfragen (`Size`, `IsOpen`) und Frametick-Events (`Loaded`, `Updated`, `Rendered`, `OnClose`, `OnResize`).
    
* `IWindow` erweitert den Vertrag um die Erzeugung von `IWindowInputContext` sowie den Abruf von `INativeWindowHandle`.
    
* `INativeWindowHandle` definiert Properties für plattformspezifische Pointer. Implementierungen stellen deren Werte bereit.
    
* `IWindowInputContext` dient als Marker-/Bridge-Vertrag für das Input-Subsystem.
    

### ❓ Welche Prozesse führt sie aus?

1. **Abstraktion von Betriebssystem-Handles**: `INativeWindowHandle` stellt plattformspezifische Zeiger für Grafik-Backends ohne Bibliotheks-Kopplung bereit.
    
2. **Ausführungs- und Lifecycle-Steuerung**: `IWindowHost` definiert die Methoden zum Starten/Stoppen der Hauptschleife sowie zum Auslösen von Render- und Update-Ticks.
    
3. **Input-Anbindung**: `IWindow` ermöglicht über `CreateInput()` die Entkopplung von OS-Nachrichten in die Engine-Input-Pipeline.
    
* **Was darf sie nicht tätigen?**: Interfaces enthalten keine eigenen Logik-Implementierungen oder Zustandsspeicherungen.
    
* **Macht sie für eine mehere Klassen Aufgaben oder für sich?**: Sie definieren standardisierte Verträge für Implementierungen (z. B. `WindowFacade`) und Konsumenten innerhalb der Engine.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Definition des öffentlichen Standards für Fenster-Metriken und Lifecycles.
        
    * Bereitstellung einer plattformneutralen Struktur für native OS-Pointer.
        
    * Entkopplung von Grafik- und Input-Systemen von konkreten Fenstersystemen.
        
    * Definition eines stabilen Public-API-Vertrags für alle Fensterimplementierungen.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die konkrete Umsetzung der OS-Nachrichtenschleife.
        
    * Die Zuweisung oder Verwaltung des Speichers nativer OS-Handles.
        
    * Das Rendern oder Verarbeiten von Input-Events.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * Die Interfaces definieren folgende Eingabe- und Ausgabesignaturen.
        
* **Output**:
    
    * `Vec2D<int>` über `Size` und `OnResize`.
        
    * `bool` über `IsOpen`.
        
    * `INativeWindowHandle` über `GetNativeHandle()`.
        
    * `IWindowInputContext` über `CreateInput()`.
        
    * `nint?` über die Properties von `INativeWindowHandle`.
        
* **Datenfluss**: Implementierungen liefern über die Properties und Rückgabewerte nativer Handles und Metriken an aufrufende Grafik- oder Input-Module. Events transportieren Delta-Zeiten (`double`) und Größenänderungen (`Vec2D<int>`).
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Das Thread-Verhalten hängt von der jeweiligen Implementierung ab. Üblicherweise blockiert `Run()` den aufrufenden Thread bis zum Schließen des Fensters.
    

### ❓ Hat es besondere Performance Regeln?

* Die Interfaces selbst verursachen keinen Laufzeit-Overhead. Performanceeigenschaften ergeben sich ausschließlich aus den jeweiligen Implementierungen.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Implementierungen können voraussetzen, dass die Fensterinitialisierung abgeschlossen ist, bevor `GetNativeHandle()` verwendet wird.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Implementierungen sollten für auf der aktuellen Plattform nicht verfügbare Handles `null` zurückgeben.

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Typische Implementierungen dieser Interfaces folgen dem folgenden Lebenszyklus:

1. **Initialization**: Fenster und Kontext werden aufgebaut (Auslösen von `Loaded`).
    
2. **Execution Loop (`Run`)**: Iteratives Durchlaufen von:
    
    * `Updated` (Update-Tick mit Delta-Zeit in Sekunden)
        
    * `Rendered` (Render-Tick mit Delta-Zeit in Sekunden)
        
    * `OnResize` (bei Größenänderungen)
        
3. **Teardown**: Empfang des Schließ-Signals (`OnClose`) und Beenden über `Close()`.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie stellt die Schnittstellensignatur für den Ablauf des Fensters und die Event-Hooks für Modul-Abonnenten bereit.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn eine Implementierung diesen Zyklus nicht korrekt abarbeitet, erhalten Abonnenten keine Update-/Render-Signale und das Fenstersystem blockiert oder reagiert nicht auf Betriebssystem-Events.

---

## 🐍 Pipeline

Nicht relevant.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    IWindow ==>|extends| IWindowHost
    IWindow .-> INativeWindowHandle
    IWindow .-> IWindowInputContext
    
    WindowFacade -.implements.-> IWindow
````

* **Interfaces**:
    
    * `IWindowHost`
        
    * `IWindow`
        
    * `INativeWindowHandle`
        
    * `IWindowInputContext`
        
* **Types & Data Structures**:
    
    * `Vec2D<int>`
        
    * `nint?`
          

---
