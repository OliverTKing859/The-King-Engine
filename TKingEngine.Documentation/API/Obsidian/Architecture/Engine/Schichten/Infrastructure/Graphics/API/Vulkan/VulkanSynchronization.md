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
  - "[[VulkanSwapchainManager]]"
Tags:
  - Documentation
  - Infrastructure
  - Vulkan
---

> [!warning] Legacy Architecture 4.x
> Diese Seite verwendet die entfernten Infrastructure-Pfade und ist nur eine historische Referenz. Der aktive Code liegt unter `TKingEngine.Graphics/Vulkan`; siehe [[Graphics Layer (WIP)]].

# 🔄 Vulkan Synchronization System

Dieses Dokument beschreibt die Architektur und den Funktionsmechanismus der Vulkan-Synchronisationsverwaltung innerhalb der TKingEngine, repräsentiert durch die Klasse `VulkanSynchronization`.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure` / `Graphics` / `API` / `Vulkan`
    
* **Namespace**: `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSynchronization`
    

### ❓ Warum existiert diese Klasse?

Die Klasse `VulkanSynchronization` besitzt und verwaltet den vollständigen Lebenszyklus aller per-Frame benötigten Vulkan-Synchronisationsobjekte (`VkSemaphore` und `VkFence`). Sie kapselt deren Erzeugung, Wiederverwendung und Freigabe, ohne selbst Rendering- oder Queue-Logik auszuführen.

Um Ressourcenkonflikte (Resource Contention) zu vermeiden und mehrstufiges Rendering (*`Multi-Frame In-Flight`*) zu ermöglichen, verwaltet diese Klasse Arrays von Fences und Semaphoren. Dadurch kann die CPU Befehle für ein künftiges Frame vorbereiten, während die GPU noch vorherige Frames verarbeitet.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Schnittstellen**:
    
    * `IDisposable` – *Standard-Schnittstelle zur kontrollierten Freigabe unmanaged GPU-Ressourcen.*
        
* **Klasseneigenschaften**:
    
    * `internal sealed` (Innerhalb des Assemblies sichtbar, kann nicht vererbt werden).
        
    * `unsafe` (Erfordert Zeigeroperationen für native Vulkan-API-Aufrufe).
        
* **Abhängigkeiten (Injected/Referenziert)**:
    
    * `Silk.NET.Vulkan.Vk` – *Silk.NET Vulkan API-Einstiegspunkt Binding.*
        
    * `Silk.NET.Vulkan.Device` – *Handhabung des logischen Vulkan-Geräts.*
        
    * `ILogger` – *Schnittstelle für Diagnose- und Fehler-Logging.*
        

### ❓ Warum wurde diese Architektur entschieden?

1. **Single Responsibility Principle (SRP)**: `VulkanSynchronization` besitzt ausschließlich Synchronisationsobjekte. Rendering, Queue Submissions, Swapchain-Acquisition und Presentation sind bewusst extern ausgelagert.
2. **Kapselung von Native Unsafe Code**: Das Erstellen, Warten, Zurücksetzen und Zerstören der nativen Handles erfordert die Arbeit mit C#-Pointern (`&`). Diese Logik wird sicher hinter sauber strukturierten C#-Methoden isoliert.
3. **Pipeline / In-Flight Management**: Die Synchronisationsobjekte werden einmal erzeugt und anschließend während der gesamten Laufzeit zyklisch wiederverwendet. Dadurch entstehen während des Renderbetriebs keine zusätzlichen Allokationen.

### ❓ Fehlerverhalten?

* **Aufruf-Fehler**: Wenn native Vulkan-Methoden (`CreateSemaphore`, `CreateFence`, `WaitForFences`, `ResetFences`) einen Ergebniscode ungleich `Result.Success` zurückgeben, protokolliert der Manager den Fehler umgehend über das `ILogger`-System.
    
* **Exceptions**: Bei jedem Fehlgeschlagenen Vulkan-API-Aufruf wird direkt eine `InvalidOperationException` geworfen, um die Weiterverarbeitung mit ungültigen GPU-State-Handles zu unterbinden.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die Klasse allokiert bei ihrer Erzeugung drei Arrays mit der festen Kapazität `MaxFramesInFlight = 3`:

1. **`ImageAvailableSemaphores`** (GPU-GPU): Signalisieren, wann ein Bild aus der Swapchain erfolgreich für das Rendering erworben wurde.
    
2. **`RenderFinishedSemaphores`** (GPU-GPU): Werden nach Abschluss der GPU-Renderarbeit signalisiert und dienen als Warteobjekt für die Präsentation des fertigen Bildes.
    
3. **`InFlightFences`** (CPU-GPU): Blockieren oder entsperren die CPU-Thread-Ausführung, bevor neue Befehle für den jeweiligen Frame-Slot übermittelt werden.
    

*Wichtige Besonderheit*: Die Fences werden im Konstruktor mit dem Flag `FenceCreateFlags.SignaledBit` initialisiert. Dadurch wird garantiert, dass der allererste Frame-Durchlauf der Engine nicht am Fence blockiert, da noch keine vorherige GPU-Arbeit aussteht.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion**: Allokiert die Objekt-Arrays und ruft intern `CreateSemaphore` sowie `CreateFence` auf.
    
2. **`WaitForFrameFence(int frameIndex)`**: Führt über `vkApi.WaitForFences` ein beliebig langes Warten (Timeout: `ulong.MaxValue`) des CPU-Threads durch, bis die GPU den Slot freigegeben hat.
    
3. **`ResetFrameFence(int frameIndex)`**: Setzt den Zustand des Fences via `vkApi.ResetFences` manuell zurück auf *unsignaled*, bevor neue Renderbefehle gequeuet werden.
    
4. **`Dispose()`**: Iteriert durch alle Indizes und zerstört schrittweise (Fences -> RenderFinished -> ImageAvailable) die nativen Handles, sofern diese ungleich `0` sind.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Erzeugung, Bereitstellung und Zerstörung von per-Frame `VkSemaphore` und `VkFence` Handles.
        
    * Gewährleistung der CPU-Blockierung via `WaitForFrameFence`.
        
    * Zurücksetzen des Fence-Status via `ResetFrameFence`.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Abrufen von Swapchain-Bildern (`vkAcquireNextImageKHR`).
        
    * Absenden von Command Buffers an die GPU-Queue (`vkQueueSubmit`).
        
    * Presentieren des Frames auf dem Bildschirm (`vkQueuePresentKHR`).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `int frameIndex` für Synchronisations-Operationen.
        
    * Native Vulkan-Kontextobjekte (`Vk`, `Device`) beim Aufruf des Konstruktors.
        
* **Output**:
    
    * Native `Semaphore[]` und `Fence[]` Arrays über öffentliche Getter.
        
    * Status-Rückmeldungen / Logging bei Fehlschlägen.
        

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* `WaitForFrameFence` ist eine **blockierende** Synchronisationsmethode, die den aufrufenden Thread anhält, bis die GPU das Signal liefert.
    
* Der Aufruf wird typischerweise vom Haupt-Render-Thread aus erfolgen.
    

### ❓ Hat es besondere Performance-Regeln?

* **Anzahl der In-Flight Frames**: Auf `3` festgelegt (Triple Buffering der Synchronisation), um Eingabeverzögerungen und CPU/GPU-Idle-Zeiten auszubalancieren.
    
* **Verleih/Zugriff**: Die Fence-Handles werden vor nativen Vulkan-Aufrufen in lokalen Variablen zwischengespeichert. Dadurch kann ihre Adresse sicher an die Unsafe-API übergeben werden und gleichzeitig werden wiederholte Arrayzugriffe vermieden.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Ein gültiges, betriebsbereites `Device`-Handle von Vulkan muss beim Aufruf des Konstruktors übergeben werden.
    
* Für jeden Ausführungszyklus eines Frame-Index muss zwingend erst `WaitForFrameFence` und unmittelbar vor dem Submit `ResetFrameFence` aufgerufen werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Invariante**: Nach der Instanziierung sind alle Fences im Zustand *Signaled*.
    
* **Disposal Guard**: Ein mehrfaches Aufrufen von `Dispose()` ist durch den `isDisposed`-Flag abgesichert und richtet keinen Schaden an.
    

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Der Nutzungszyklus dieser Klasse ist an den Per-Frame Render Loop Cycle der Engine gekoppelt.

Pro Frame-Slot verwendet der Render Loop die bereitgestellten Synchronisationsprimitive nach folgendem Muster:

`Start Frame` ──> `WaitForFrameFence(i)` ──> `ResetFrameFence(i)` ──> `Queue Submit` ──> `GPU Execution` ──> `Signal Fence(i)` ──> `Frame End`

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie stellt die Synchronisationsbedingungen für jeden Frame-Slot sicher:

1. **`WaitForFrameFence`** blockiert den aufrufenden CPU-Thread, bis die GPU den vorherigen Durchlauf dieses Frame-Slots abgeschlossen hat.
    
2. **`ResetFrameFence`** setzt den Fence vor der nächsten Queue Submission auf den Zustand *Unsignaled*, damit die GPU ihn nach Abschluss der neuen Arbeit erneut signalisieren kann.
    

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

* **Ressourcen-Races (Race Conditions)**: Wenn `WaitForFrameFence` übersprungen wird, kann die Engine einen Frame-Slot erneut verwenden, obwohl die GPU die vorherige Arbeit noch nicht abgeschlossen hat. Dies kann zu Datenrennen bei Frame-spezifischen Ressourcen wie Command Buffern oder Per-Frame Buffern führen.
    
* **Ungültiger State**: Wird `ResetFrameFence` vor der Einreichung vergessen, bleibt der Fence im Zustand *Signaled*. Das System meldet sofortige Fertigstellung, wodurch die Synchronisation wirkungslos wird.
      

Wird `ResetFrameFence` vor der Queue Submission vergessen, bleibt der Fence signalisiert. Die nächste CPU-Warteoperation kann dadurch sofort erfolgreich zurückkehren, obwohl keine neue GPU-Arbeit abgeschlossen wurde. Die Host-GPU-Synchronisation verliert dadurch ihre Schutzfunktion.

---

## 🐍 Pipeline

### ❓ Wie fügt sich die Synchronisation in die Rendering-Pipeline ein?

Die Klasse stellt Synchronisationsprimitive bereit, welche der Rendering-Pipeline erlauben, CPU- und GPU-Ausführung sicher zu koordinieren. Die tatsächliche Steuerung des Frame-Ablaufs erfolgt durch den externen Render Loop:

```
[ CPU Thread ]
      │
      ├──> 1. WaitForFrameFence(frameIndex)  ───> [ Wartet bis GPU Frame-Index beendet hat ]
      │
      ├──> 2. ResetFrameFence(frameIndex)    ───> [ Setzt Fence auf unsignaled ]
      │
      ├──> 3. Acquire Next Image             ───> Signaliert: ImageAvailableSemaphore[frameIndex]
      │
      ├──> 4. Queue Submit                   ───> Wartet auf: ImageAvailableSemaphore[frameIndex]
      │                                           Signaliert: RenderFinishedSemaphore[frameIndex]
      │                                           Signaliert: InFlightFence[frameIndex] (bei GPU-Fertigstellung)
      │
      └──> 5. Queue Present                  ───> Wartet auf: RenderFinishedSemaphore[frameIndex]
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    EngineLoop[Render Loop / Main Thread] -->|1. WaitForFrameFence| SyncMgr[VulkanSynchronization]
    EngineLoop -->|2. ResetFrameFence| SyncMgr
    
    SyncMgr -->|Nützt| VkDevice[Silk.NET Vulkan Device]
    SyncMgr -->|Loggt in| Logger[ILogger / Console]
    
    SyncMgr -->|Erzeugt/Hält| SemAvailable[ImageAvailableSemaphores Array]
    SyncMgr -->|Erzeugt/Hält| SemFinished[RenderFinishedSemaphores Array]
    SyncMgr -->|Erzeugt/Hält| Fences[InFlightFences Array]
    
    SemAvailable .->|Wird genutzt von| QueueSubmit[GPU Queue Submission / Swapchain]
    SemFinished .->|Wird genutzt von| QueueSubmit
    Fences .->|Wird signalisiert von| QueueSubmit
```

* **Classes & Structs**:
    
    * `Vk`
        
    * `Device`
        
    * `Semaphore`
        
    * `Fence`
        
* **Interfaces**:
    
    * `ILogger`
        
    * `IDisposable`

---
