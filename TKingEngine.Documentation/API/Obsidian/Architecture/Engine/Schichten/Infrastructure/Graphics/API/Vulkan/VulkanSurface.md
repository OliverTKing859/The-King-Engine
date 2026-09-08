---
Datum: 01.08.2026
Status: Legacy
Architektur: 4.x
Ersetzt durch: "[[Graphics Layer (WIP)]]"
Siehe auch:
  - "[[VulkanBackend]]"
  - "[[VulkanCommand]]"
  - "[[VulkanCore]]"
  - "[[VulkanDevice]]"
  - "[[VulkanDiagnostics]]"
  - "[[VulkanPasses]]"
  - "[[VulkanPipeline]]"
  - "[[VulkanRenderer]]"
  - "[[VulkanResource]]"
  - "[[VulkanShader]]"
  - "[[VulkanSwapchain]]"
  - "[[VulkanSwapchainManager]]"
  - "[[VulkanSynchronization]]"
Tags:
  - Documentation
  - Infrastructure
  - Vulkan
---

> [!warning] Legacy Architecture 4.x
> Diese Seite verwendet die entfernten Infrastructure-Pfade und ist nur eine historische Referenz. Der aktive Code liegt unter `TKingEngine.Graphics/Vulkan`; siehe [[Graphics Layer (WIP)]].

# 🪞 VulkanSurface

Die Klasse `VulkanSurface` kapselt die Erstellung und Zerstörung eines nativen `VkSurfaceKHR`-Handles und fungiert als Brücke zwischen der nativen Betriebssystem-Fensterschnittstelle und der Vulkan-Präsentationsarchitektur.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespace**: 
    
    * **Schnittstelle**: `System.IDisposable`
        
    * **Implementierung**: `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSurface`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um die Erstellung und Lebensdauer eines Vulkan `SurfaceKHR` Handles zu kapseln.

Sie übersetzt plattformspezifische Fensterinformationen (`HWND`, `HINSTANCE` usw.) in ein Vulkan-kompatibles Präsentationsziel, welches später von einer Swapchain verwendet wird.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IDisposable` – *Schnittstelle für das deterministische Freigeben von unmanaged Vulkan-Ressourcen.*
        
    * `INativeWindowHandle` – *Liefert native Fenster-Handles (z. B. HWND, HINSTANCE) des Betriebssystems.*
        
* **Verwendete Typen**:
    
    * `Vk` – *Silk.NET Vulkan API-Einstiegspunkt.*
        
    * `Instance` – *Vulkan-Instanz-Handle, das Besitzer der Surface ist.*
        
    * `KhrSurface` – *Funktionszeiger-Tabelle der Vulkan KHR-Surface-Erweiterung.*
        
    * `KhrWin32Surface` – *Funktionszeiger-Tabelle für Win32-spezifische Surface-Erstellung.*
        
    * `SurfaceKHR` – *Natives Vulkan Surface Handle.*
        
* **Klasseneigenschaften**:
    
    * `internal sealed unsafe` (Intern gekapselt, kann nicht vererbt werden, verwendet Zeigeroperationen).
        

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur Kapselt die betriebssystemspezifischen Aufrufe zur Surface-Erstellung hinter einer einheitlichen Instanz, um die Vulkan-Grafikarchitektur von plattformspezifischen Details zu trennen.

* **Gründe für das Design:**
    
    * **Plattform-Kapselung:** Aktuell übernimmt die Klasse die Plattformauswahl intern. Für zukünftige Multi-Plattform-Unterstützung sollte die Erstellung über plattformspezifische Surface-Provider oder eine Factory abstrahiert werden.
        
    * **Ressourcensicherheit:** Implementiert `IDisposable` mit einem Zustandsschutz (`isDisposed`), um Leaks des nativen Handles zu verhindern.
        

### ❓ Fehlerverhalten?

* **Was passiert genau bei Exception Fehlern?**:
    
    * Wenn die Erweiterung `VK_KHR_surface` auf der Vulkan-Instanz nicht verfügbar ist, wird eine `InvalidOperationException` geworfen.
        
    * Wenn das aktuelle Betriebssystem nicht unterstützt wird (aktuell nur Windows/Win32 implementiert), wird eine `PlatformNotSupportedException` geworfen.
        
    * Wenn auf Windows `VK_KHR_win32_surface` fehlt, die nativen Fenster-Handles (`HWND` oder `HINSTANCE`) `null` sind oder die native Funktion `CreateWin32Surface` kein `Result.Success` zurückgibt, wird jeweils eine `InvalidOperationException` geworfen.
        
* **Werden Fehler behandelt oder weitergegeben?**:
    
    * Fehler werden durch Prüfung der Rückgabewerte und Erweiterungen erkannt und direkt als spezifische Exceptions an den Aufrufer weitergegeben.
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Beim Instanziieren prüft `VulkanSurface` das Vorhandensein der `VK_KHR_surface`-Erweiterung auf der übergebenen Vulkan-Instanz. Die Klasse lädt die benötigten Vulkan Surface Extensions, wählt anhand der Zielplattform die passende Erstellungsmethode und erzeugt daraus ein natives `SurfaceKHR` Handle.

Das Fenster selbst wird nicht verwaltet.

### ❓ Welche Prozesse führt sie aus?

1. **Erweiterungsprüfung:** Validierung von `VK_KHR_surface` über `TryGetInstanceExtension`.
    
2. **Plattformauswahl:** Ermittelt die verfügbare native Präsentationsschnittstelle. Aktuell wird ausschließlich Win32 unterstützt.
    
3. **Win32-Surface-Erstellung (`CreateWin32Surface`):**
    
    * Laden der `VK_KHR_win32_surface`-Erweiterung.
        
    * Validierung von `HWND` und `HINSTANCE`.
        
    * Befüllung der `Win32SurfaceCreateInfoKHR`-Struktur und Aufruf von `CreateWin32Surface`.
        
4. **Disposal (`Dispose`):** Ruft `DestroySurface` auf der `KhrSurface`-Erweiterung auf, setzt `Handle` auf den Standardwert zurück und setzt das Flag `isDisposed`.
    
* **Was darf sie nicht tätigen?**: Sie darf nicht nach der Zerstörung der übergeordneten Vulkan-Instanz (`Instance`) zerstört werden.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie verwaltet das Präsentations-Surface stellvertretend für das Fenstersystem und die Grafik-Pipeline der Engine.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für:**
    
    * Erstellung eines Vulkan `SurfaceKHR`.
        
    * Verwaltung der Surface-Lebensdauer.
        
    * Aufruf der benötigten KHR-Erweiterungen.
        
* **Nicht verantwortlich für:**
    
    * Erstellung oder Verwaltung des Fensters.
        
    * Erstellung einer Swapchain.
        
    * Präsentation von Frames.
        
    * Verwaltung der Vulkan Queue.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `Vk vkApi` (API-Instanz)
        
    * `Instance vkInstance` (Vulkan-Instanz)
        
    * `INativeWindowHandle nativeWindow` (Liefert `Hwnd` und `HInstance`)
        
* **Output**:
    
    * `SurfaceKHR Handle` (Öffentliche Property mit dem nativen Surface-Handle)
        
* **Datenfluss**: Native Fensterzeiger (`HWND`, `HINSTANCE`) fließen bei der Instanziierung hinein, werden in Vulkan-CreateInfo-Strukturen konvertiert und das daraus resultierende `SurfaceKHR`-Handle wird als Property nach außen bereitgestellt.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Die Klasse besitzt keine interne Synchronisation. Die Lebensdauerverwaltung muss vom übergeordneten Vulkan-Lifecycle synchronisiert werden.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Eine gültige, aktive `Instance` und `Vk`-API-Instanz.
    
* Das Fenster muss ein gültiges `INativeWindowHandle` mit initialisiertem `Hwnd` und `HInstance` bereitstellen.
    
* Auf dem Host-System muss die Erweiterung `VK_KHR_surface` (sowie plattformspezifisch `VK_KHR_win32_surface`) in der Instanz aktiviert sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: `Dispose()` kann mehrfach aufgerufen werden, ohne Fehler zu erzeugen (Idempotenz durch `isDisposed`-Guard).
    
* **Invariante**: `Handle` verweist nach erfolgreicher Konstruktion auf ein gültiges Vulkan Surface Handle, sofern die Klasse nicht disposed wurde.
    
* **Reihenfolge-Abhängigkeit**: Das `VulkanSurface` MUSS explizit zerstört werden, bevor das übergeordnete `Instance`-Objekt bei der Engine-Abschaltung zerstört wird.
    

---

## 🩷 Cycle

*Nicht relevant.*

---

## 🐍 Pipeline

Die Klasse befindet sich zwischen Window-System und Swapchain-Erstellung.

Ablauf:

```mermaid
graph TD
    Window[Native Window Handle] --> Surface[VulkanSurface]
    Surface --> VkSurface[VkSurfaceKHR]
    VkSurface --> Swapchain[VulkanSwapchain]
    Swapchain --> Present[QueuePresentKHR]
```
---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    App[Engine / Surface Allocator] -->|1 Instanziiert| VulkanSurface[VulkanSurface]
    
    VulkanSurface .->|implementiert| IDisposable[IDisposable]
    VulkanSurface -->|verwendet| NativeWindow[INativeWindowHandle]
    VulkanSurface -->|nutzt API| VkApi[Vk API EntryPoint]
    VulkanSurface -->|gebunden an| VkInstance[Instance]

    subgraph Surface Creation
        VulkanSurface -->|prüft / lädt| KhrSurfaceExt[KhrSurface Extension]
        VulkanSurface -->|prüft / lädt| KhrWin32Ext[KhrWin32Surface Extension]
        KhrWin32Ext -->|erzeugt| VkSurfaceHandle[SurfaceKHR Handle]
    end

    subgraph Teardown
        VulkanSurface -->|ruft DestroySurface auf| KhrSurfaceExt
    end

```

* **Interfaces**:
    
    * `System.IDisposable`
        
    * `TKingEngine.Abstractions.Module.Window.Handle.INativeWindowHandle`
        
* **Systeme / Typen**:
    
    * `Silk.NET.Vulkan.Vk`
        
    * `Silk.NET.Vulkan.Instance`
        
    * `Silk.NET.Vulkan.SurfaceKHR`
        
    * `Silk.NET.Vulkan.Extensions.KHR.KhrSurface`
        
    * `Silk.NET.Vulkan.Extensions.KHR.KhrWin32Surface`
        

---
