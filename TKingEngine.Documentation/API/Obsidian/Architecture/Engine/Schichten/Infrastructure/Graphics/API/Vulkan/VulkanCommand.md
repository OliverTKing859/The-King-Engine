---
Datum: 01.08.2026
Status: Legacy
Architektur: 4.x
Ersetzt durch: "[[Graphics Layer (WIP)]]"
Siehe auch:
  - "[[VulkanBackend]]"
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
> Diese Seite verwendet die entfernten Infrastructure-Pfade und ist nur eine historische Referenz. Der aktive Code liegt unter `TKingEngine.Graphics/Vulkan`; siehe [[Graphics Layer (WIP)]].

# 🌋 Vulkan Command Subsystem

Das Vulkan Command Subsystem umfasst die drei Klassen `VulkanCommandPool`, `VulkanCommandBuffer` und `VulkanCommandRecorder`. Gemeinsam bilden sie die Low-Level-Verwaltungs- und Aufzeichnungsschicht für Vulkan-Befehle innerhalb der Grafik-Infrastruktur der TKingEngine.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespaces**: 
    
    * **Implementierung**: 
        
        * `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommand.VkCommandPool` (`VulkanCommandPool`)
            
        * `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommand.VkCommandBuffer` (`VulkanCommandBuffer`)
            
        * `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommand.VkCommandRecorder` (`VulkanCommandRecorder`)
            

### ❓ Warum existiert diese Klasse?

* `VulkanCommandPool`: Existiert zur Kapselung und Verwaltung des nativen `VkCommandPool`-Handles, gebunden an eine konkrete Graphics-Queue-Familie. Sie stellt die zugrundeliegende Speicherressource bereit, aus der Command Buffer allokiert werden.
    
* `VulkanCommandBuffer`: Existiert zur Allokation, Lebensdauer-Verfolgung und Zustandskontrolle (`Begin`, `End`, `Reset`) primärer Vulkan-Command-Buffer-Handles pro Frame in Flight (`VulkanSynchronization.MaxFramesInFlight`).
    
* `VulkanCommandRecorder`: Existiert als leichte Aufzeichnungsabstraktion für häufig verwendete Vulkan-`vkCmd*`-Befehle. Die Klasse kapselt wiederkehrende Vulkan-Aufrufe (`vkCmdSetViewport`, `vkCmdSetScissor`, `vkCmdBeginRenderPass`, `vkCmdEndRenderPass`) und schreibt diese in einen bereits aktiven Command Buffer.
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IDisposable` – *Implementiert von `VulkanCommandPool` und `VulkanCommandBuffer` zur kontrollierten Freigabe nativer Vulkan-Ressourcen.*
        
* **Klasseneigenschaften**:
    
    * `internal sealed unsafe class VulkanCommandPool`
        
    * `internal sealed unsafe class VulkanCommandBuffer`
        
    * `internal sealed unsafe class VulkanCommandRecorder`
        
* **Direkte Kopplungen im Quellcode**:
    
    * `VulkanCommandPool` allokiert native `CommandPool`-Ressourcen über das logische Device `Device` und die API-Referenz `Vk`.
        
    * `VulkanCommandBuffer` benötigt eine Instanz/ein Handle von `CommandPool` (`VulkanCommandPool`) als Quelle zur Allokation und greift auf die Invariante `VulkanSynchronization.MaxFramesInFlight` zu.
        
    * `VulkanCommandRecorder` benötigt externe native Handles (`CommandBuffer`, `RenderPass`, `Framebuffer`, `Extent2D`, `ClearValue`), um Operationen auf der `Vk`-API auszuführen.
        

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur trennt die drei Hauptaspekte der Vulkan-Befehlsverarbeitung streng voneinander ab: Speicherverwaltung (Pool), Puffer-Lebensdauer/Zustand (Buffer) und konkrete Aufzeichnungslogik (Recorder).

**Gründe für das Design:**
    
    * **Entkopplung der Verantwortlichkeiten:** Der Recorder besitzt weder den Speicher (Pool) noch die Command Buffer oder Framebuffer. Er zeichnet lediglich Stateless-Befehle auf bestehende Handles auf.
        
    * **Strukturierte Frames in Flight:** `VulkanCommandBuffer` allokiert exakt die Anzahl an Buffern, die durch `VulkanSynchronization.MaxFramesInFlight` vorgegeben ist, was paralleles Frame-Processing ermöglicht.
        
    * **Flexibilität:** `VulkanCommandPool` setzt das Flag `CommandPoolCreateFlags.ResetCommandBufferBit`, sodass Puffer einzeln über `VulkanCommandBuffer.Reset()` zurückgesetzt werden können, ohne den gesamten Pool zu zerstören.
        

### ❓ Fehlerverhalten?

Fehler bei nativen Vulkan-Aufrufen (`CreateCommandPool`, `AllocateCommandBuffers`, `BeginCommandBuffer`, `EndCommandBuffer`, `ResetCommandBuffer`) werden protokolliert und lösen eine explizite `InvalidOperationException` aus.

* **Fehlerbehandlung**: Native Fehlschläge (`result != Result.Success`) werden im Logger erfasst und schlagen durch Throw einer `InvalidOperationException` an den Aufrufer fehl.
    
* **Zustandsvalidierung**: In `VulkanCommandBuffer` wird bei unzulässigen Zustandsübergängen (z.B. `Begin()` während bereits aufgezeichnet wird, `End()` ohne aktive Aufzeichnung, `Reset()` während Aufzeichnung) direkt eine `InvalidOperationException` geworfen, bevor native APIs aufgerufen werden.
    
* **`VulkanCommandRecorder`** validiert keine Vulkan-Objektzustände. Er setzt voraus, dass sich der übergebene Command Buffer bereits im Recording-Zustand befindet und alle nativen Handles gültig sind.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

* `VulkanCommandPool`: Erstellt beim Aufruf des Konstruktors über `CreateCommandPool()` ein `VkCommandPool`-Handle für die angegebene Queue-Family mit dem Flag `ResetCommandBufferBit`. Bei `Dispose()` wird der Pool via `DestroyCommandPool` freigegeben.
    
* `VulkanCommandBuffer`: Allokiert im Konstruktor ein Array von `CommandBuffer`-Handles mit der Länge `VulkanSynchronization.MaxFramesInFlight`. Steuert über `Begin(frameIndex)` (mit Flag `OneTimeSubmitBit`), `End(frameIndex)` und `Reset(frameIndex)` den Lebenszyklus des Puffers. Bei `Dispose()` werden die Puffer via `FreeCommandBuffers` an den Parent-Pool zurückgegeben.
    
* `VulkanCommandRecorder`: Bietet parameterisierte Methoden (`SetViewport`, `SetScissor`, `BeginRenderPass`, `EndRenderPass`), die direkte `Cmd*`-Aufrufe an der übergebenen `Vk`-Instanz für ein Ziel-`CommandBuffer`-Handle durchführen und Diagnose-Traces ausgeben.
    

### ❓ Welche Prozesse führt sie aus?

1. **VulkanCommandPool.CreateCommandPool:** Erstellt die native Command-Pool-Ressource für die GPU-Graphics-Queue.
    
2. **VulkanCommandBuffer.AllocateCommandBuffer:** Allokiert primäre Command Buffer für alle Frames in Flight aus dem übergebenen Pool.
    
3. **VulkanCommandBuffer.Begin:** Versetzt den Puffer für einen bestimmten Frame-Index in den Recording-Zustand (`OneTimeSubmitBit`).
    
4. **VulkanCommandRecorder.SetViewport / SetScissor:** Befüllt native Vulkan-Strukturen (`Viewport`, `Rect2D`) und zeichnet dynamische Pipeline-Zustände auf.
    
5. **VulkanCommandRecorder.BeginRenderPass:** Erstellt eine `RenderPassBeginInfo`-Struktur (mit `SubpassContents.Inline` und Clear-Value) und startet den Render Pass auf dem Puffer.
    
6. **VulkanCommandRecorder.EndRenderPass:** Beendet den aktiven Render Pass auf dem Puffer.
    
7. **VulkanCommandBuffer.End:** Schließt die Befehlsaufzeichnung für den Frame ab und macht den Puffer bereit zur Queue-Übermittlung.
    
8. **VulkanCommandBuffer.Reset:** Setzt einen Puffer nach der Ausführung wieder in den unaufgezeichneten Initialzustand zurück.
    
9. **Disposal Processes:** Geordnetes Freigeben der Command Buffer (`FreeCommandBuffers`) und Zerstören des Pools (`DestroyCommandPool`).
    
* **Was darf sie nicht tätigen?**:
    
    * `VulkanCommandRecorder` darf keine Puffer, Render Passes oder Framebuffer besitzen oder instanziieren.
        
    * `VulkanCommandBuffer` darf keine Befehle aufzeichnen, während `isRecording` den Wert `false` hat.
        
    * `VulkanCommandBuffer` darf Puffer nicht zurücksetzen (`Reset`), während sie aufgezeichnet werden (`isRecording == true`).
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führen spezialisierte Low-Level-Grafikaufgaben für das Vulkan-Rendersystem der Engine aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Bereitstellung und Lebensdauerverwaltung des nativen `CommandPool`-Handles (`VulkanCommandPool`).
        
    * Allokation, Verwaltung des Recording-Zustands, Zurücksetzen und Freigabe der nativen Command Buffer pro Frame.
        
    * Übersetzung von Viewport-, Scissor- und RenderPass-Befehlen in Vulkan `vkCmd*`-Aufrufe (`VulkanCommandRecorder`).
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die Verwaltung oder Erstellung von logischen Devices (`Device`), Render Passes oder Framebuffern.
        
    * Die Übermittlung (Submission) von Command Buffern an Grafik-Queues oder deren Synchronisation (Fences/Semaphores).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `Vk`-API-Instanz, `Device`-Handle, Queue-Family-Index.
        
    * Native Parameter: `CommandBuffer`, `Extent2D`, `RenderPass`, `Framebuffer`, `ClearValue`, Frame-Indizes.
        
* **Output**:
    
    * `VulkanCommandPool.Handle`: Aktives `CommandPool`-Handle.
        
    * `VulkanCommandBuffer.Handles`: Array von allokierten `CommandBuffer`-Handles.
        
    * Befehlsströme, die direkt in die übergebenen Vulkan Command Buffer aufgezeichnet werden.
        
* **Datenfluss**: Parameter für Viewport, Scissor oder Render Pass fließen in den `VulkanCommandRecorder`, welcher diese über Struct-Allokationen in native `vkApi.Cmd*`-Aufrufe konvertiert und direkt in das angegebene `CommandBuffer`-Handle schreibt.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit für multithreaded Aufrufe synchronisiert. Befehle auf einem Command Buffer oder Puffer-Zustandsänderungen müssen extern koordiniert werden.
    

### ❓ Hat es besondere Performance Regeln?

* **OneTimeSubmitBit Optimization:** Aufzeichnungen in `VulkanCommandBuffer.Begin` nutzen `CommandBufferUsageFlags.OneTimeSubmitBit`, was dem Treiber eine optimierte Einmal-Ausführung pro Frame signalisiert.
    
* **Stack Allokation & Unsafe Direct Pointers:** `VulkanCommandRecorder` und `VulkanCommandBuffer` nutzen Unsafe-Pointer (`fixed`, Ptr-Passage) und Allokation auf dem Stack für Aufruf-Strukturen, um Heap-Allokationen während des Render-Loops zu vermeiden.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Gültige `Vk`- und `Device`-Instanzen müssen beim Konstruktoraufruf übergeben werden.
    
* Für `BeginRenderPass` müssen `RenderPass`, `Framebuffer` und `Extent2D` zueinander kompatibel sein. Der übergebene `CommandBuffer` muss sich bereits im Recording-Zustand befinden.
    
* Für Aufrufe am `VulkanCommandRecorder` müssen die übergebenen native Handles (`CommandBuffer`, `RenderPass`, `Framebuffer`) gültig sein und sich im entsprechenden Zustand befinden (z.B. geöffneter Recording-Zustand des Command Buffers).
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: `VulkanCommandBuffer.Handles` enthält immer genau `VulkanSynchronization.MaxFramesInFlight` Elemente nach erfolgreicher Allokation.
    
* **Invariante**: Die aktuelle Implementierung erlaubt zu jedem Zeitpunkt nur einen aktiven Recording-Vorgang, da der Recording-Zustand global über `isRecording` verwaltet wird. Dies ist eine Implementierungsentscheidung und keine Vulkan-Einschränkung.
    
* **Disposal Invariante**: Mehrfaches Aufrufen von `Dispose()` auf `VulkanCommandPool` oder `VulkanCommandBuffer` ist durch Guard-Flags (`isDisposed`) sicher und wirkungslos.
    

---

## 🩷 Cycle

*Nicht relevant.* (Keine direkte Implementierung von Engine-Orchestrator- oder Lifecycle-Tick-Phasen.)

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das folgende Diagramm zeigt den Ablauf der Vorbereitung, Aufzeichnung und Freigabe von Command Buffern im Subsystem:

```mermaid
graph TD
    Init[VulkanCommandPool Init] -->|1. CreateCommandPool| PoolHandle[VkCommandPool Handle]
    PoolHandle -->|2. AllocateCommandBuffers| BufferAlloc[VulkanCommandBuffer.Handles]
    
    BufferAlloc -->|3. Begin frameIndex| BeginState[Recording State: True]
    
    BeginState -->|4. SetViewport| Recorder[VulkanCommandRecorder]
    BeginState -->|5. SetScissor| Recorder
    BeginState -->|6. BeginRenderPass| Recorder
    Recorder -->|7. vkCmd* Calls| NativeBuffer[Native VkCommandBuffer]
    BeginState -->|8. EndRenderPass| Recorder
    
    NativeBuffer -->|9. End frameIndex| EndState[Recording State: False]
    EndState -->|10. External Queue Submission| ExternalQueue[Vulkan Queue Execution]
    ExternalQueue -->|11. Reset frameIndex| BufferAlloc
```

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
graph TD
    Device[Device Context] .-> VulkanCommandPool
    Device .-> VulkanCommandBuffer
    
    VkApi[Silk.NET Vulkan Vk API] .-> VulkanCommandPool
    VkApi .-> VulkanCommandBuffer
    VkApi .-> VulkanCommandRecorder
    
    VulkanCommandPool -->|befüllt Handle| CommandPoolHandle[CommandPool]
    CommandPoolHandle -->|wird benötigt von| VulkanCommandBuffer
    
    VulkanSynchronization[VulkanSynchronization.MaxFramesInFlight] -->|bestimmt Kapazität von| VulkanCommandBuffer
    
    VulkanCommandBuffer -->|Hält Array von| CommandBufferHandle[CommandBuffer Handles]
    
    CommandBufferHandle .->|wird übergeben an| VulkanCommandRecorder
```

* **Interfaces**:
    
    * `IDisposable`
        
* **Klassen & Structs**:
    
    * `VulkanCommandPool`
        
    * `VulkanCommandBuffer`
        
    * `VulkanCommandRecorder`
        
    * `VulkanSynchronization`
        
    * `Silk.NET.Vulkan.Vk`
        
    * `Silk.NET.Vulkan.Device`
        
    * `Silk.NET.Vulkan.CommandPool`
        
    * `Silk.NET.Vulkan.CommandBuffer`
        
    * `Silk.NET.Vulkan.RenderPass`
        
    * `Silk.NET.Vulkan.Framebuffer`
        
    * `Silk.NET.Vulkan.Extent2D`
        
    * `Silk.NET.Vulkan.ClearValue`
        

---
