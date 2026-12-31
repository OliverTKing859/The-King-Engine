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

# 🛣️ VulkanRenderPass

Die Klasse `VulkanRenderPass` ist ein nativer Wrapper für den Vulkan-Render-Pass und kapselt die Erstellung sowie das Ressourcenmanagement des zugrundeliegenden native `VkRenderPass`-Handles ab.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespace**: 
    
    * **Schnittstelle**: `System.IDisposable`
        
    * **Implementierung**: `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkPasses.VkRenderPass.VulkanRenderPass`
        

### ❓ Warum existiert diese Klasse?

Die Klasse kapselt die Beschreibung eines Vulkan-RenderPasses einschließlich Attachments, Layout-Übergängen, Subpasses und Synchronisationsabhängigkeiten. Anschließend erstellt und verwaltet sie das native `VkRenderPass`-Objekt. Sie nimmt die Konfiguration der Attachment-Beschreibungen, Subpass-Definitionen und Synchronisationsabhängigkeiten für das Rendern in den Swapchain-Bildern vor, ohne dass das restliche System die unmanaged Vulkan-C-API direkt aufrufen muss.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IDisposable` – *Schnittstelle zur Freigabe der nativen Vulkan-Ressourcen.*
        
* **Klasseneigenschaften**:
    
    * `internal sealed unsafe` (Kann nicht vererbt werden, Zugriff auf Interop-/Pointer-Ebene).
        

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur isoliert die Erstellung und Freigabe des nativen Handles direkt innerhalb einer einzelnen Klasse, um eine sichere Ressourcenverwaltung auf Low-Level-Ebene zu bieten.

* **Gründe für das Design:**
    
    * **Entkopplung & Kapselung:** Verbirgt die 5-stufige Vulkan-Initialisierungssequenz (Attachment, Reference, Subpass, Dependency, RenderPassCreateInfo) vor externen Aufrufern.
        
    * **Klarer Lebenszyklus:** Die Freigabe erfolgt explizit über das `IDisposable`-Muster, wodurch Double-Free-Fehler vermieden werden.
        
    * **Pipelinebeschreibung:** Zentralisiert sämtliche Informationen über Attachments, Layout-Übergänge und Subpasses in einer Vulkan-Ressource.
        

### ❓ Fehlerverhalten?

* **Exception-Verhalten**: Bei einem Fehler während der Ausführung von `vkApi.CreateRenderPass` (wenn der Rückgabewert ungleich `Result.Success` ist) wird eine `InvalidOperationException` geworfen.
    
* **Fehlerbehandlung**: Das Fehlerergebnis von Vulkan wird protokolliert und anschließend als Exception an den Aufrufer weitergereicht.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Bei Instanziierung führt der Konstruktor direkt die private Methode `CreateRenderPass` aus. Diese baut in fünf sequentiellen Schritten die nativen Vulkan-Strukturen auf (AttachmentDescription, AttachmentReference, SubpassDescription, SubpassDependency und RenderPassCreateInfo) und übergibt sie an `vkApi.CreateRenderPass`. Das erzeugte `RenderPass`-Handle wird in der Eigenschaft `Handle` gespeichert. Das Aufräumen erfolgt über `Dispose()`.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion & Erstellung (`CreateRenderPass`)**:
    
    * Step 1: Definiert die `AttachmentDescription` für das Color-Attachment (Clear on Load, Store on Store, Format-Anpassung an Swapchain, Layout-Übergang von `Undefined` zu `PresentSrcKhr`).
        
    * Step 2: Konfiguriert die `AttachmentReference` (Index 0, Optimal Layout).
        
    * Step 3: Konfiguriert die `SubpassDescription` für den Graphics-Pipeline-Bindepunkt.
        
    * Step 4: Konfiguriert die `SubpassDependency` für die Synchronisation mit externen Swapchain-Präsentationsschritten (`SubpassExternal` zu Subpass 0).
        
    * Step 5: Erstellt `RenderPassCreateInfo`, ruft `vkApi.CreateRenderPass` auf und speichert bei Erfolg das erzeugte `RenderPass`-Handle.
        
2. **Entsorgung (`Dispose`)**:
    
    * Prüft das Flag `isDisposed`.
        
    * Ruft `vkApi.DestroyRenderPass` auf, falls das Handle gültig ist (`Handle.Handle != 0`).
        
    * Setzt `Handle` auf `default`.
        

* **Was darf sie nicht tätigen?**: Sie darf nicht das Lifecycle-Management des Swapchains oder der Framebuffer übernehmen.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie erfüllt die Aufgabe der native Handle-Verwaltung für den Grafik-Sublayer.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Die Konfiguration und Erstellung des nativen `VkRenderPass`-Handles.
        
    * Die Freigabe des `VkRenderPass`-Handles über `vkApi.DestroyRenderPass`.
        
    * Die Aufrechterhaltung des Gültigkeitszustands von `Handle`.
        
    * Die Definition der Attachment-Layouts und deren Übergänge innerhalb des RenderPasses.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die Lebensdauer und Verwaltung der Swapchain-Bilder.
        
    * Die Erstellung und Verwaltung von Framebuffern.
        
    * Tiefen-Attachments (Depth attachments), Multisampling (MSAA) oder deferred rendering Pipelines (im aktuellen Code als TODO markiert).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `Vk vkApi` (API-Funktionstabelle)
        
    * `Device vkDevice` (Logisches Vulkan-Gerät)
        
    * `Format swapchainImageFormat` (Bildformat für das Color-Attachment)
        
* **Output**:
    
    * `RenderPass Handle` (Eigenschaft für den Zugriff auf das native RenderPass-Handle)
        
    * Debug- und Fehlermeldungen über ILogger
        
* **Datenfluss**: Die Eingabeparameter fließen über den Konstruktor in die Erstellungsmethode, welche nach der nativer Vulkan-Allokation das `RenderPass`-Handle in der Property `Handle` speichert.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Nicht thread-sicher. Es finden keine Synchronisationsmechanismen (Locks) statt.
    

### ❓ Hat es besondere Performance Regeln?

* Die eigentlichen Kosten entstehen durch den nativen Vulkan-Aufruf `vkApi.CreateRenderPass`. Diese Operation erfolgt einmalig während der Initialisierung und nicht pro Frame.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Gültige Instanzen von `Vk`, `Device` und ein gültiges `Format` müssen beim Aufruf des Konstruktors übergeben werden.
    
* Das übergebene Swapchain-Format muss vom logischen Vulkan-Gerät unterstützt werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Idempotentes Entsorgungsverhalten in `Dispose()` (Schutz vor Double-Free durch `isDisposed`-Guard und `Handle.Handle != 0`-Prüfung).
    
* **Invariante**: Nach vollständiger Entsorgung (`Dispose`) hat die Eigenschaft `Handle` den Wert `default`.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Klasse implementiert das **Lifecycle**-Muster über `IDisposable`:

1. **Initialization**: Aufruf des Konstruktors und interne Ausführung von `CreateRenderPass`.
    
2. **Runtime** (Bereitstellung des RenderPass über Handle)
    
3. **Dispose**: Aufruf von `Dispose()`, um native Ressourcen über Vulkan freizugeben.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie initialisiert die nativer Vulkan-Ressource bei Instanziierung und gibt sie beim Beenden kontrolliert frei.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird `Dispose()` nicht aufgerufen, bleibt das native `VkRenderPass`-Handle auf der GPU/im Treiber belegt, was zu einem nativer Speicherleck (GPU Resource Leak) führt.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

```mermaid
graph TD
    Attachment[Step 1: Color Attachment Description] --> Reference[Step 2: Color Attachment Reference]
    Reference --> Subpass[Step 3: Subpass Description]
    Subpass --> Dependency[Step 4: Subpass Dependency]
    Dependency --> CreateInfo[Step 5: Render Pass Create Info]
    CreateInfo --> NativeCall[vkApi.CreateRenderPass]
    NativeCall -->|RenderPass| HandleProp[Handle Property]

```

Das Diagramm beschreibt den internen 5-stufigen Erstellungsprozess des `VkRenderPass`-Handles innerhalb der Methode `CreateRenderPass`.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    VulkanRenderPass .->|implementiert| IDisposable
    VulkanRenderPass -->|verwendet| Vk[Silk.NET.Vulkan.Vk]
    VulkanRenderPass -->|verwendet| Device[Silk.NET.Vulkan.Device]
    VulkanRenderPass -->|erzeugt| RenderPass[Silk.NET.Vulkan.RenderPass]
```

* **Interfaces**:
    
    * `System.IDisposable`
        
* **Systeme / API**:
        
    * `Silk.NET.Vulkan.Vk`
        
    * `Silk.NET.Vulkan.Device`
        
    * `Silk.NET.Vulkan.RenderPass`
        
    * `Silk.NET.Vulkan.Format`
        

---
