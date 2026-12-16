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
  - "[[VulkanSurface]]"
  - "[[VulkanSwapchain]]"
  - "[[VulkanSynchronization]]"
Tags:
  - Documentation
  - Infrastructure
  - Vulkan
  - Swapchain
---

> [!warning] Legacy Architecture 4.x
> Diese Seite beschreibt noch die entfernte EventBus-Anbindung. Im aktiven Pfad gelangen Extents ueber `GraphicsFrame` und `IGraphicsBackend.Resize` zum Swapchain-Manager; siehe [[Graphics Layer (WIP)]].

# 🧠 Vulkan-Swapchain-System

Dieses Dokument beschreibt die Architektur und den Funktionsmechanismus des Vulkan-Swapchain-Managements innerhalb der TKingEngine, bestehend aus der Schnittstelle `IVulkanSwapchainInvalidationHandler` und der steuernden Implementierung `VulkanSwapchainManager`.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure` / `Abstractions`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Infrastructure.Graphics.API.Vulkan.Swapchain`
        
    * **Implementierung**: `TKingEngine.Infrastructure.Graphics.API.Vulkan.VKSwapchain.VkSwapchainManager`
        

### ❓ Warum existiert diese Klasse?

Die Schnittstelle `IVulkanSwapchainInvalidationHandler` dient als Abstraktionsgrenze zwischen dem Windowing-Layer und dem GPU-Backend. Sie ermöglicht es Windowing-Komponenten, Swapchain-Invalidierungen bei Größenänderungen auszulösen, ohne eine direkte Abhängigkeit zu Vulkan-Implementierungsdetails zu halten.

Kombiniert damit existiert die Klasse `VulkanSwapchainManager` als zentrale Steuerungseinheit für den gesamten Lebenszyklus der Vulkan-Swapchain. Sie verwaltet die Initialisierung, die verzögerte Neuerstellung sowie den Lebenszyklus der Vulkan-Swapchain und stellt sicher, dass Rekonstruktionen ausschließlich an gültigen Frame-Grenzen erfolgen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IVulkanSwapchainInvalidationHandler` – *Schnittstelle zur Signalisierung von Framebuffer-Größenänderungen ohne direkte Vulkan-Kopplung.*
        
    * `IDisposable` – *Standard-Schnittstelle zur Freigabe von Ressourcen.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `unsafe` (Nutzt Zeigeroperationen für Vulkan-API-Aufrufe).
        

#### **Schnittstellen-Dokumentationen**

##### `IVulkanSwapchainInvalidationHandler`

* **Methoden**:
    
    * `OnSwapchainInvalidated(uint width, uint height)` – *Markiert den Swapchain-Zustand als veraltet (dirty) und speichert die neuen Zielabmessungen für eine spätere, sichere Replikation am Frame-Übergang.*
        

### ❓ Warum wurde diese Architektur entschieden?

Die Entkopplung über `IVulkanSwapchainInvalidationHandler` und die verzögerte Abarbeitung im `VulkanSwapchainManager` wurden gewählt, um Thread-Sicherheit und GPU-Synchronisationsgarantien einzuhalten. 

* **Gründe für das Design:**
    
    * **Vermeidung direkter Resource-Reallocation im Event-Handler:** Fensterskalierungsevents treffen asynchron ein. Eine sofortige Zerstörung/Neuallokation von Vulkan-Objekten während eines aktiven Renderpasses würde Abstürze verursachen.
        
    * **Abstraktion:** Das Window-System benötigt kein Wissen über Vulkan-Handles, sondern meldet lediglich geänderte Dimensionsdaten.
        
    * **Treiber-Optimierung:** Durch die Wiederverwendung des alten Swapchain-Handles (`oldHandle`) kann der Vulkan-Treiber die Speicherverteilung intern optimieren.
        
    * **`DeviceWaitIdle`()**
        

### ❓ Fehlerverhalten?

* **Behandlung bei Extension-Abfrage:** Wenn die erforderlichen Device- oder Instance-Extensions (`VK_KHR_swapchain` bzw. `VK_KHR_surface`) nicht vorhanden sind, schlägt die Initialisierung im Konstruktor mit einer `InvalidOperationException` fehl.
    
* **Behandlung bei Surface-Abfragen:** Wenn die Abfrage der Surface-Capabilities fehlschlägt oder keine unterstützten Surface-Formate bzw. Present-Modes vom Treiber zurückgegeben werden, wird ebenfalls eine `InvalidOperationException` geworfen.
    
* **Weitergabe:** Fehler während der Vulkan-API-Aufrufe führen zu Exceptions und unterbrechen die Erstellung des Managers.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Der `VulkanSwapchainManager` abonniert bei der Instanziierung das `WindowResizedEvent` über den `IEventBus`. Wenn ein Event eingeht oder `OnSwapchainInvalidated` direkt aufgerufen wird, prüft die Klasse die Abmessungen. Sind diese 0 (z. B. bei Minimierung), wird der Zustand `IsMinimized` auf `true` gesetzt und die Neuerstellung ausgesetzt. Ansonsten werden die Maße als `pendingWidth` und `pendingHeight` gespeichert und ein atomarer Dirty-Flag (`swapchainDirty`) gesetzt.

Zu Beginn eines Frames wird `EnsureSwapchain()` aufgerufen. Ist der Dirty-Flag gesetzt, wartet der Manager mittels `vkApi.DeviceWaitIdle` auf den Abschluss aller GPU-Operationen, baut eine neue Swapchain unter Verwendung von `SwapchainBuildInfo` auf und zerstört anschließend die alten Abhängigkeiten sowie das alte Handle.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:** Fragt Extensions ab, abonniert Resize-Events und baut die initiale Swapchain auf.
    
2. **OnSwapchainInvalidated:** Empfängt neue Abmessungen, aktualisiert den Minimierungszustand und setzt atomar das Dirty-Flag.
    
3. **EnsureSwapchain:** Verifiziert den Minimierungszustand. Tauscht das Dirty-Flag atomar aus und stößt bei Bedarf die Neuerstellung (Recreation) der Swapchain an.
    
4. **RecreateSwapchain:** Stoppt die GPU (`DeviceWaitIdle`), sichert das alte Handle, baut eine neue Swapchain und zerstört die veralteten Render-Ressourcen.
    
5. **Dispose:** Wartet auf GPU-Muss-Zustand, meldet Event-Subskriptionen ab und gibt sämtliche verwalteten Swapchain-Ressourcen frei.
    
* **Was darf sie nicht tätigen?**: `OnSwapchainInvalidated` darf keine unmittelbare Allokation oder Zerstörung von GPU-Ressourcen durchführen.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie verwaltet die Swapchain-Ressourcen stellvertretend für das Render-Subsystem der Engine.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Die Verwaltung des gesamten Lebenszyklus der Vulkan-Swapchain.
        
    * Die verzögerte und thread-sichere Neuerstellung bei Fensterskalierungen.
        
    * Die Abfrage von Surface-Capabilities, Formaten und Present-Modes der GPU.
        
    * Die ordnungsgemäße GPU-Synchronisation (`DeviceWaitIdle`) vor dem Ersetzen von Ressourcen.
        
    * **`EventBridge`**: Die Entkopplung zwischen Window-System und Vulkan-Backend über den Invalidierungsmechanismus.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die eigentliche Erzeugung von Render-Events im Window-Layer.
        
    * Die Ausführung von konkreten Zeichenbefehlen innerhalb des Renderpasses.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * Vulkan-Core-Handles (`Vk`, `Instance`, `PhysicalDevice`, `Device`, `SurfaceKHR`).
        
    * Framebuffer-Abmessungen (`uint width`, `uint height`).
        
    * `WindowResizedEvent` über den `IEventBus`.
        
* **Output**:
    
    * Eine einsatzbereite `VulkanSwapchain`-Instanz über die Property `Swapchain`.
        
    * Statusinformation über `IsMinimized` und den Rückgabewert von `EnsureSwapchain()`.
        
* **Datenfluss**: Window-Resize-Events speisen Abmessungen ein -> `OnSwapchainInvalidated` setzt interne Flags -> `EnsureSwapchain` liest die Flags -> GPU-Properties werden über `QueryBuildInfo` in `SwapchainBuildInfo` strukturiert -> `VulkanSwapchain` wird neu generiert.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Das Setzen des Dirty-Flags erfolgt thread-sicher über atomare Operationen (`Interlocked.Exchange`).
    
* `EnsureSwapchain` und die Neuerstellung der Swapchain MÜSSEN auf dem Haupt-Render-Thread ausgeführt werden.
    

### ❓ Hat es besondere Performance Regeln?

* Zerstörungen und Neuallokationen werden verzögert, um Teardown-Overhead während aktiver Render-Operationen zu vermeiden.
    
* Das alte Swapchain-Handle wird beim Rebuild übergeben, um dem Treiber Speicherallokations-Optimierungen zu ermöglichen.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Verfügbarkeit der Vulkan-Erweiterungen `VK_KHR_swapchain` und `VK_KHR_surface`.
    
* `EnsureSwapchain()` muss zwingend vor dem Aufzeichnen oder Absenden von Frame-Renderbefehlen aufgerufen werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Solange das Fenster minimiert ist (`width == 0` oder `height == 0`), wird kein Render-Durchlauf erlaubt (`EnsureSwapchain` gibt `false` zurück) und der Rebuild ausgesetzt.
    
* **Garantie:** Resize-Events führen niemals unmittelbar Vulkan-Ressourcenoperationen aus. Stattdessen werden ausschließlich Statusinformationen gespeichert und die eigentliche Rekonstruktion bis zum nächsten sicheren Frame-Übergang verschoben.
    
* **Invariante**: Vor dem Ersetzen und Zerstören von Swapchain-Ressourcen wird garantiert, dass die GPU im Idle-Zustand ist (`DeviceWaitIdle`).
    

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
    EventBus[IEventBus] -->|1 WindowResizedEvent| Manager[VulkanSwapchainManager]
    WinHandler[IVulkanSwapchainInvalidationHandler] .->|implementiert durch| Manager
    
    Manager -->|setzt Flag & Dimensions| PendingState[pendingWidth / pendingHeight / swapchainDirty]
    
    RenderLoop[Render Pipeline / Main Thread] -->|2 Call EnsureSwapchain| Manager
    Manager -->|3 Query Capabilities| KhrSurface[KhrSurface Extension]
    
    KhrSurface -->|Erstellt Snapshot| BuildInfo[SwapchainBuildInfo]
    Manager -->|4 Instanziiert & Baut| Swapchain[VulkanSwapchain]
    Manager -->|5 Greift zu auf| KhrSwapchain[KhrSwapchain Extension]

```

* **Classes**:
    
    * `VulkanSwapchain`
        
    * `WindowResizedEvent`
        
    * `SwapchainBuildInfo`
        
* **Interfaces**:
    
    * `IVulkanSwapchainInvalidationHandler`
        
    * `IEventBus`
        
    * `IDisposable`
        

---
