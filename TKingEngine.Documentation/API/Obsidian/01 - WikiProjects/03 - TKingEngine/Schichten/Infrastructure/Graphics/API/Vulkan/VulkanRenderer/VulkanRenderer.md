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
> Diese Seite verwendet die entfernten Infrastructure-Pfade und ist nur eine historische Referenz. Der aktive Code liegt unter `TKingEngine.Graphics/Vulkan`; siehe [[Graphics Layer (WIP)]].

# 🖥️ Vulkan-Renderer

Die Klasse `VulkanRenderer` bildet den zentralen Koordinationspunkt für den gesamten Rendering-Prozess pro Frame innerhalb des Vulkan-Grafiksystems der Engine. Sie steuert den sequentiellen Ablauf von Bildakquise, Befehlsaufzeichnung, Queue-Übermittlung und Präsentation auf dem Bildschirm.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespace**: 
    
    * **Implementierung**: `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkRender.VkRenderer`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um als primärer Orchestrator den *Acquire → Record → Submit → Present*-Workflow für jeden Frame geordnet und deterministisch auszuführen. Sie kapselt die phasenbasierte Ausführung der Vulkan-Pipeline, ohne selbst die Low-Level-GPU-Ressourcen zu besitzen oder deren Lebensdauer zu verwalten.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * Keine Schnittstellen explizit implementiert.
        
* **Klasseneigenschaften**:
    
    * `internal`
        
    * `sealed` (Kann nicht vererbt werden).
        
    * `unsafe` (Verwendet Zeigeroperationen für Vulkan-API-Aufrufe).
        
* **Verwendete Klassen / Komponenten**:
    
    * `Silk.NET.Vulkan.Vk` – *Vulkan-API-Einstiegspunkt für direkte Queue-Submit- und Draw-Aufrufe.*
        
    * `Silk.NET.Vulkan.Device` – *Logisches Vulkan-Gerät.*
        
    * `Silk.NET.Vulkan.Queue` – *Handles für Graphics-Queue und Present-Queue.*
        
    * `Silk.NET.Vulkan.Extensions.KHR.KhrSwapchain` – *Extension-Wrapper für Bildakquise und Präsentation.*
        
    * `VulkanSwapchainManager` – *Manager zur Validierung und Bereitstellung des Swapchain-Zustands.*
        
    * `VulkanSwapchain` – *Repräsentiert die aktive Swapchain inklusive Extent und Handles.*
        
    * `VulkanRenderPass` – *Kapselt den aktiven Vulkan-Render-Pass.*
        
    * `VulkanFrameBuffer` – *Stellt die Framebuffer-Handles bereit.*
        
    * `VulkanCommandBuffer` – *Verwaltet den primären Command-Buffer und dessen Lifecycle.*
        
    * `VulkanCommandRecorder` – *Hilfsklasse zum Aufzeichnen von Render-Pass-, Viewport- und Scissor-Befehlen.*
        
    * `VulkanSynchronization` – *Verwaltet Synchronisationsobjekte (Fences und Semaphoren) für Multi-Frame-In-Flight.*
        
    * `VulkanGraphicsPipeline` – *Enthält das gebundene Grafikkompilat (Pipeline State).*
        
    * `VulkanScene` – *Liefert die Geometrie- und Vertexdaten (z. B. TriangleMesh) für den Zeichenvorgang.*
        

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur trennt die Lebensdauerverwaltung der Vulkan-Ressourcen von der Frame-Orchestrierung. Der Renderer besitzt keine GPU-Ressourcen, kennt jedoch die notwendigen Schnittstellen, um den Rendering-Ablauf auszuführen.

* **Gründe für das Design:**
    
    * **Inversion of Control / Dependency Injection:** Alle Abhängigkeiten und GPU-Handles werden im Konstruktor übergeben. Der Renderer übernimmt keine direkte Verantwortung für die Lebensdauer der GPU-Objekte.
        
    * **Entkopplung:** Low-Level-Details wie Synchronisation, Command-Recording, Pipeline-Verwaltung und Swapchain-Lifecycle sind in eigene spezialisierte Klassen ausgelagert.
        

### ❓ Fehlerverhalten?

Fehler bei der Queue-Übermittlung werden als Ausnahme weitergegeben, während abweichende Swapchain-Zustände abgefangen und behandelt werden.

* **Swapchain-Abweichungen:** Wenn `AcquireNextImage` oder `QueuePresent` die Ergebnisse `VK_ERROR_OUT_OF_DATE_KHR` oder `VK_SUBOPTIMAL_KHR` zurückgeben, wird der aktuelle Frame vorzeitig abgebrochen (Warnung geloggt), damit die Swapchain im nächsten Frame neu erzeugt werden kann. Es wird keine Exception geworfen.
    
* **Inkonsistenter Zustand:** Falls `EnsureSwapchain()` `true` liefert, aber nachgelagerte Ressourcen (`Swapchain`, `RenderPass`, `FrameBuffer`) `null` sind, wird eine `InvalidOperationException` geworfen.
    
* **Submit-Fehler:** Wenn `vkApi.QueueSubmit` ein Ergebnis ungleich `Result.Success` liefert, wird eine `InvalidOperationException` geworfen.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die Klasse führt in ihrer Methode `RenderFrame()` den vollständigen sequentiellen Ablauf zur Bereitstellung eines Frames aus. Sie liest die aktuellen Swapchain-Ressourcen aus, synchronisiert den CPU- und GPU-Fortschritt über Fences, zeichnet die Befehle in den Command Buffer auf, übergibt diese an die Graphics-Queue und schickt das Ergebnis an die Present-Queue.

### ❓ Welche Prozesse führt sie aus?

1. **Swapchain-Validierung:** Prüft via `vkSwapchainManager.EnsureSwapchain()`, ob das Fenster minimiert oder die Swapchain ungültig ist.
    
2. **CPU-GPU Synchronisation:** Blockiert die CPU via `WaitForFrameFence`, bis die GPU den vorherigen Frame abgearbeitet hat.
    
3. **Bildakquise:** Holt den nächsten verfügbaren Swapchain-Image-Index via `khrSwapchain.AcquireNextImage`.
    
4. **Fence Reset:** Setzt den Fence für den aktuellen Frame via `ResetFrameFence` zurück.
    
5. **Command-Buffer Reset & Begin:** Setzt den primären Command-Buffer zurück und startet die Aufzeichnung.
    
6. **Render-Pass Aufzeichnung:**
    
    * Startet den Render-Pass (`BeginRenderPass`) mit Clear-Farbe (Schwarz: `0.0f, 0.0f, 0.0f, 1.0f`).
        
    * Setzt Viewport und Scissor.
        
    * Bindet die Graphics-Pipeline (`CmdBindPipeline`).
        
    * Bindet Vertex-Buffer der Szene (`CmdBindVertexBuffers`).
        
    * Führt den Zeichenaufruf durch (`CmdDraw`).
        
    * Beendet den Render-Pass (`EndRenderPass`).
        
    * Vulkan führt notwendige Attachment Layout Transitions entsprechend der RenderPass-Konfiguration aus.
        
7. **Command-Buffer End:** Beendet die Aufzeichnung des Command-Buffers.
    
8. **Queue Submit:** Reicht den Command-Buffer bei der Graphics-Queue ein (`QueueSubmit`) unter Einbindung von `ImageAvailableSemaphore` und `RenderFinishedSemaphore`.
    
9. **Presentation:** Übergibt das gerenderte Bild über `khrSwapchain.QueuePresent` an die Present-Queue.
    
10. **Frame Index Switch:** Erhöht und rotiert den Frame-Index `currentFrame` basierend auf `VulkanSynchronization.MaxFramesInFlight`.
    
* **Was darf sie nicht tätigen?**: Sie darf keine Low-Level-GPU-Ressourcen direkt erzeugen, freigeben oder deren Lebensdauer eigenständig verwalten.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt die Koordinationsaufgaben des Rendering-Prozesses für das Gesamtsystem aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Steuerung und Einhaltung der sequentiellen Render-Pipeline pro Frame.
        
    * Korrekte Zuordnung und Inkrementierung des `currentFrame`-Index für Multi-Frame-Synchronisation.
        
    * Abwicklung der Interaktion zwischen Command Buffers, Semaphoren, Fences und Queues.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die Erzeugung und Zerstörung von Vulkan-Devices, Swapchains, Render-Passes oder Pipelines.
        
    * Die direkte Verwaltung der Low-Level-Geometrie und Vertex-Speicher.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * Geometrie- und Vertexdaten aus `VulkanScene` (`TriangleMesh.VertexBuffer`).
        
    * Synchronisationsobjekte (`Semaphores`, `Fences`) aus `VulkanSynchronization`.
        
    * Swapchain-Zustände und Framebuffer aus `VulkanSwapchainManager`.
        
* **Output**:
    
    * Kommandos in Vulkan-Command-Buffers.
        
    * Übermittlung von Render-Workloads an die `graphicsQueue`.
        
    * Übermittlung des Fertigen Bildes an die `presentQueue`.
        
* **Datenfluss**: Szene- und Geometriedaten fließen zusammen mit den Invarianz-Parametern der Swapchain in den Command-Buffer-Aufzeichnungsprozess ein. Der aufgezeichnete Buffer wird an die GPU-Graphics-Queue gesendet, welche nach der Ausführung das Bild für die Present-Queue freigibt.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Rendering Thread Context**: RenderFrame() muss auf dem Thread ausgeführt werden, der den Vulkan Device- und Presentation-Kontext verwaltet. Die Klasse ist nicht für parallele Frame-Aufrufe ausgelegt.
    
* **Not Thread-Safe**: Nicht für den parallelen Aufruf aus mehreren Threads ausgelegt.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Gültige, voll-initialisierte Instanzen aller im Konstruktor geforderten Vulkan-Komponenten.
    
* Aufruf von `RenderFrame()` setzt voraus, dass das Fenster nicht minimiert und die Swapchain betriebsbereit ist.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Strikte Einhaltung der Reihenfolge *Acquire → Record → Submit → Present*.
    
* **Garantie**: Sicheres, fehlerfreies Abbrechen der Frame-Ausführung bei Fenster-Minimierung oder veralteter Swapchain ohne Anwendungsabsturz.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Klasse bedient den **Lifecycle pro Frame** im Runtime-Betrieb:

```

RenderFrame() Entry ➔ EnsureSwapchain ➔ WaitForFrameFence ➔ AcquireNextImage ➔ ResetFrameFence ➔ Reset/Begin CommandBuffer ➔ Record RenderPass & Draw ➔ End CommandBuffer ➔ QueueSubmit ➔ QueuePresent ➔ Advance currentFrame

````

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie fungiert als Ausführer des per-Frame Rendering-Cycles und verbindet dabei die Logik der verschiedenen Vulkan-Subsysteme.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird die Methode `RenderFrame()` nicht aufgerufen, findet keine Weiterleitung von Grafikbefehlen an die GPU statt. Es werden keine neuen Bilder gerendert oder auf dem Bildschirm dargestellt.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

[EnsureSwapchain] ➔ [WaitForFrameFence] ➔ [AcquireNextImage] ➔ [ResetFrameFence] ➔ [Reset/Begin CommandBuffer] ➔ [Record RenderPass & Draw] ➔ [End CommandBuffer] ➔ [QueueSubmit] ➔ [QueuePresent]

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Renderer[VulkanRenderer] .->|verwendet API| VkApi[Silk.NET.Vulkan.Vk]
    Renderer -->|steuert Validierung| SwapchainMgr[VulkanSwapchainManager]
    SwapchainMgr -->|liefert| Swapchain[VulkanSwapchain]
    Swapchain -->|enthält| RenderPass[VulkanRenderPass]
    Swapchain -->|enthält| FrameBuffer[VulkanFrameBuffer]
    
    Renderer -->|steuert Recording Ablauf| CmdBuffer
    
    Renderer -->|synchronisiert CPU/GPU| Sync[VulkanSynchronization]
    Renderer -->|holt Bild| Khr[KhrSwapchain]
    
    Renderer -->|verwalte Lifecycle| CmdBuffer[VulkanCommandBuffer]
    Renderer -->|zeichnet Kommandos| CmdRecorder[VulkanCommandRecorder]
    
    Renderer -->|bindet State| Pipeline[VulkanGraphicsPipeline]
    Renderer -->|liest Geometrie| Scene[VulkanScene]
    
    Renderer -->|sendet Befehle| GraphicsQueue[Graphics Queue]
    Renderer -->|präsentiert Bild| PresentQueue[Present Queue]
````

* **Systeme / Komponenten**:
    
    * `VulkanSwapchainManager`
        
    * `VulkanCommandBuffer`
        
    * `VulkanCommandRecorder`
        
    * `VulkanSynchronization`
        
    * `VulkanGraphicsPipeline`
        
    * `VulkanScene`
        
    * `KhrSwapchain`
        

---
