---
Datum: 01.08.2026
Status: Legacy
Architektur: 4.x
Ersetzt durch: "[[Graphics Layer (WIP)]]"
Siehe auch:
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
  - "[[VulkanSwapchainManager]]"
  - "[[VulkanSynchronization]]"
Tags:
  - Documentation
  - Infrastructure
  - Vulkan
---

> [!warning] Legacy Architecture 4.x
> Pfade, Namespaces und Vertraege auf dieser Seite beschreiben den abgeloesten Infrastructure-Stand. Die aktive Vulkan-Implementierung liegt unter `TKingEngine.Graphics/Vulkan`; siehe [[Graphics Layer (WIP)]].

# 🧠 Vulkan Graphics Backend & Context Architecture

Die Klassen `VulkanBackend` und `VulkanContext` bilden das Herzstück des Vulkan-Grafiksubsystems innerhalb der TKingEngine. Sie fungieren als High-Level-Brücke zur Rendering-API sowie als Composition Root für die physikalische und logische Orchestrierung sämtlicher Vulkan-Laufzeitobjekte.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure.Graphics`
    
* **Namespace**: 
    
    * **Schnittstelle**: `TKingEngine.Abstractions.Infrastructure.Graphics.Backend`
        
    * **Implementierung**: `TKingEngine.Infrastructure.Graphics.API.Vulkan`
        

### ❓ Warum existiert diese Klasse?

* **`VulkanBackend`**: Existiert als konkrete High-Level-Implementierung des `IRendererBackend`-Vertrags, um dem Rest der Engine eine von konkreten Vulkan-Aufrufen isolierte Schnittstelle für das Rendering-Lifecycle-Management anzubieten.
    
* **`VulkanContext`**: Existiert als Composition Root des Vulkan-Subsystems. Sie erstellt, verbindet und verwaltet den Lebenszyklus aller Vulkan-spezifischen Laufzeitkomponenten. Neben der Dependency-Verkabelung übernimmt sie die initiale Erstellung zentraler GPU-Ressourcen wie Pipeline und Renderer.
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IRendererBackend` – *Schnittstelle für grafik-engine-agnostische Rendering-Backends (implementiert durch `VulkanBackend`).*
        
    * `IDisposable` – *Standard-Schnittstelle zur expliziten Entsorgung von Ressourcen (implementiert durch `VulkanBackend` und `VulkanContext`).*
        
    * `INativeWindowHandle` – *Schnittstelle für den nativen Fenster-Handle der Anwendung.*
        
    * `IEventBus` – *Schnittstelle für das Anwendungs-Event-System (u. a. für Swapchain-Resizes).*
        
* **Klasseneigenschaften**:
    
    * `VulkanBackend`: `internal sealed`
        
    * `VulkanContext`: `internal sealed unsafe`
        
* **Komposition & Abhängigkeiten**:
    
    * `VulkanBackend` besitzt und steuert den Lifecycle einer `VulkanContext`-Instanz (`vkCoreContext`).
        
    * `VulkanContext` instanziiert und orchestriert die folgenden Subsysteme:
        
        * `VulkanDeviceContext`
            
        * `VulkanSurface`
            
        * `VulkanPhysicalLogicalDevice`
            
        * `VulkanSwapchainManager`
            
        * `VulkanCommandPool`
            
        * `VulkanCommandBuffer`
            
        * `VulkanCommandRecorder`
            
        * `VulkanSynchronization`
            
        * `VulkanGraphicsPipeline`
            
        * `VulkanScene`
            
        * `VulkanRendererResources`
            
        * `VulkanRenderer`
            

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur basiert auf dem **Composition Root Pattern** und der strikten Trennung zwischen Engine-Abstraktion und API-spezifischer Implementierung.

**Gründe für das Design:**
    
* **Entkopplung:** `VulkanBackend` hält die Engine frei von Vulkan-spezifischem C# / Silk.NET Code.
    
* **Deterministischer Lifecycle:** Vulkan-Ressourcen hängen stark voneinander ab (z. B. muss eine Surface vor dem Logical Device existieren). `VulkanContext` erzwingt eine strikte Konstruktions- und eine exakt umgekehrte Disposals-Reihenfolge.
    
* **Wartbarkeit:** Durch die Auslagerung einzelner Aufgaben in dedizierte Subsysteme (z. B. `VulkanSwapchainManager`, `VulkanRenderer`) bleibt der Kontext eine übersichtliche Verdrahtungsinstanz.
    

### ❓ Fehlerverhalten?

* In `VulkanContext` wird bei fehlerhafter RenderPass-Handle-Existenz nach dem Initial-Swapchain-Build eine `InvalidOperationException` geworfen.
    
* Beim Fehlen der geforderten SPIR-V Shader-Dateien auf dem Datenträger wird eine `FileNotFoundException` geworfen.
    
* Schlägt die Vulkan-Shader-Erstellung (`CreateShaderModule`) oder die Abfrage der Device-Extension `VK_KHR_swapchain` fehl, wird eine `InvalidOperationException` ausgelöst.
    
* Fehler werden nicht intern verschluckt, sondern geloggt und an den Aufrufer weitergegeben.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`VulkanBackend` nimmt beim Erzeugen Parameter wie den Fenster-Handle, den EventBus und den Logger entgegen. Beim Aufruf von `Initialize()` wird ein `VulkanContext` instanziiert. Dieser baut sequentiell die gesamte Vulkan-Pipeline auf, liest Shader-Dateien ein, erstellt die Graphics Pipeline und macht den `VulkanRenderer` startklar. 

Bei jedem Aufruf von `RenderFrame()` delegiert `VulkanBackend` an `VulkanContext.Render()`, welche wiederum `VulkanRenderer.RenderFrame()` ausführt.

### ❓ Welche Prozesse führt sie aus?

1. **Backend Initialization:** Verzögerte Allokation der Vulkan-Instanzen über `VulkanContext`.
    
2. **Subsystem Wiring (Sequentielle Initialisierung in `VulkanContext`):**
    
    * Instanziierung von `VulkanDeviceContext` (VkInstance, Debug Messenger).
        
    * Erstellung der `VulkanSurface` (Verbindung zum OS-Fenster).
        
    * Auswahl von `VulkanPhysicalLogicalDevice` (Physical & Logical Device, Queues).
        
    * Initialisierung des `VulkanSwapchainManager`.
        
    * Erstellung von Command Pool, Command Buffer, Command Recorder und Synchronisationsobjekten.
        
    * Laden der kompilierten SPIR-V Shader-Binärdateien.
        
    * Erstellung der Vulkan `ShaderModule` aus den geladenen SPIR-V Daten.
        
    * Zuweisung der Vertex-Daten über `VulkanScene`.
        
    * Abfrage der KHR-Swapchain Extension und Initialisierung des `VulkanRenderer`.
        
3. **Frame Rendering:** Durchführen des Render-Cycles (`Acquire` $\rightarrow$ `Record` $\rightarrow$ `Submit` $\rightarrow$ `Present`).
    
4. **Swapchain Resizing:** Markieren der Swapchain als ungültig für die Invalidation auf dem nächsten Frame-Boundary.
    
5. **Teardown / Disposal:** Warten auf den GPU-Idle-Zustand (`vkDeviceWaitIdle`) und schrittweises Entsorgen aller Komponenten in exakt umgekehrter Reihenfolge ihrer Erstellung.
    
* **Was darf sie nicht tätigen?**: `VulkanBackend` darf keine direkten Vulkan-API-Calls durchführen. `VulkanContext` darf keine freie Rendering-Logik außerhalb der definierten Subsysteme ausführen.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellt die Infrastruktur-Grundlage für das gesamte Grafiksystem der Engine bereit.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Die High-Level-Brücke zwischen Engine-Core und Vulkan (`VulkanBackend`).
        
    * Die strikte Reihenfolge beim Erzeugen und Zerstören der Vulkan-Ressourcen (`VulkanContext`).
        
    * Die Bereitstellung von Methoden zum Rendern von Frames und Resizen der Canvas.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die konkrete mathematische Frame-Timing-Berechnung (wird via `FrameContext` übergeben).
        
    * Die detaillierte Befehlsaufzeichnung auf Command-Buffer-Ebene (überlässt dies `VulkanCommandRecorder` und `VulkanRenderer`).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `INativeWindowHandle` (Nativer OS-Fenster-Handle).
        
    * `IEventBus` (Engine-Eventbus).
        
    * `FrameContext` (Enthält Timing-Metadaten wie FrameId und DeltaTime).
        
    * Pfade zu SPIR-V Shader-Dateien (`.spv`).
        
* **Output**:
    
    * Gerenderte Bilder/Frames auf der nativen Fenster-Oberfläche via Swapchain Presentation.
        
* **Datenfluss**: `FrameContext` fließt in `RenderFrame()` hinein $\rightarrow$ `VulkanContext.Render()` übergibt Daten an den `VulkanRenderer` $\rightarrow$ GPU-Befehle werden gerendert und präsentiert.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Die Ausführung von Render- und Lifecycle-Methoden muss auf dem zugewiesenen Main-/Render-Thread erfolgen.
    

### ❓ Hat es besondere Performance Regeln?

* Die Initialisierung erzeugt alle langlebigen Vulkan-Ressourcen.
    
* Der VulkanContext selbst führt im Renderpfad keine Heap-Allokationen aus.
    
* Die Allokationsfreiheit des kompletten Render-Loops wird durch VulkanRenderer und abhängige Systeme garantiert.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Gültige Instanzen von `INativeWindowHandle`, `IEventBus` und `ILogger`.
    
* Vorhandensein der kompilierte SPIR-V Shader-Dateien im Ausführungsverzeichnis (`Graphics/API/Vulkan/Assets/Shaders/Triangle/...`).
    
* Die `VK_KHR_swapchain` Extension muss vom Grafiktreiber/Gerät unterstützt werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Vollständig deterministischer Aufbau aller Vulkan-Objekte.
    
* **Garantie**: Sichere Entsorgung ohne GPU-Use-After-Free-Fehler durch vorgeschaltetes `vkDeviceWaitIdle`.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Klassen beteiligen sich an folgenden Phasen:

1. **Initialization:** `VulkanBackend.Initialize()` instanziiert `VulkanContext`.
    
2. **Runtime / Tick:** `RenderFrame(FrameContext)` wird pro Frame aufgerufen.
    
3. **Dispose:** `Shutdown()` / `Dispose()` gibt alle GPU-Ressourcen frei.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie steuert den kompletten Lebenszyklus des Render-Backends von der ersten GPU-Allokation bis zum geordneten Herunterfahren.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Ohne Aufruf von `Initialize()` bleibt das Backend unbenutzbar. Wird `Dispose()` beim Herunterfahren nicht ausgeführt, führt dies zu Memory-Leaks auf der GPU und unsauberen Treiber-Zuständen.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

`VulkanBackend` .-> IRendererBackend
       |
       --> Creates & Owns
       v
`VulkanContext`
       |
       .-> 1. VulkanDeviceContext
       .-> 2. VulkanSurface
       .-> 3. VulkanPhysicalLogicalDevice
       .-> 4. VulkanSwapchainManager
       .-> 5. VulkanCommandPool
       .-> 6. VulkanCommandBuffer
       .-> 7. VulkanCommandRecorder
       .-> 8. VulkanSynchronization
       .-> 9. VulkanGraphicsPipeline
       .-> 10. VulkanScene
       .-> 11. VulkanRendererResources
       .-> 12. VulkanRenderer

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Engine[Engine Lifecycle] -->|1 Initialize| Backend[VulkanBackend]
    Backend -->|instanziiert| Context[VulkanContext]

    subgraph Construction Order in VulkanContext
        Context .-> DevCtx[VulkanDeviceContext]
        Context .-> Surf[VulkanSurface]
        Context .-> Dev[VulkanPhysicalLogicalDevice]
        Context .-> Swap[VulkanSwapchainManager]
        Context .-> CmdPool[VulkanCommandPool]
        Context .-> CmdBuf[VulkanCommandBuffer]
        Context .-> CmdRec[VulkanCommandRecorder]
        Context .-> Sync[VulkanSynchronization]
        Context .-> Pipe[VulkanGraphicsPipeline]
        Context .-> Scene[VulkanScene]
        Context .-> Res[VulkanRendererResources]
        Context .-> Ren[VulkanRenderer]
        
        Ren --> Swap
        Ren --> Pipe
        Ren --> Scene
        Ren --> Sync
    end

    Engine -->|2 RenderFrame| Backend
    Backend -->|Render| Context
    Context -->|RenderFrame| Ren

    Engine -->|3 Resize| Backend
    Backend -->|RecreateSwapchain| Swap

    Engine -->|4 Dispose / Shutdown| Backend
    Backend -->|Dispose| Context
    Context -->|DeviceWaitIdle & Reverse Cleanup| DevCtx
```

* **Interfaces**:
    
    * `IRendererBackend`
        
    * `IDisposable`
        
    * `INativeWindowHandle`
        
    * `IEventBus`
        
* **Klassen / Subsysteme**:
    
    * `VulkanContext`
        
    * `VulkanBackend`
        
    * `VulkanRenderer`
        
    * `VulkanSwapchainManager`
        
    * `VulkanGraphicsPipeline`
        

---
