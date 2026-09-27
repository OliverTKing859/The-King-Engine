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

# 🌋 VulkanGraphicsPipeline

Die Klasse `VulkanGraphicsPipeline` kapselt eine native **Vulkan Graphics Pipeline** sowie das dazugehörige **Pipeline Layout**. Sie verwaltet die Konfiguration der Fixed-Function-Hardwarezustände, Shader-Stage-Anbindungen, dynamische States (Viewport/Scissor) und die Bindung an einen Render Pass.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespace**: 
    
    * **Implementierung**: `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkPipeline.VkGraphicsPipeline`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um ein Vulkan Graphics Pipeline State Object zu erstellen und dessen native Lebensdauer zu verwalten.

Sie verbindet Shader-Stages, Vertex-Input-Beschreibung, Fixed-Function-State-Konfiguration und PipelineLayout zu einem verwendbaren VkPipeline Objekt.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IDisposable` – *Standard-Schnittstelle zur Freigabe der nativen Vulkan-Ressourcen.*
        
* **Abhängigkeiten / Interaktionen**:
    
    * `Vk` (`Silk.NET.Vulkan`) – *API-Funktionstabelle zur Interaktion mit Vulkan.*
        
    * `Device` (`Silk.NET.Vulkan`) – *Logisches Vulkan-Gerät, welches Eigentümer der GPU-Ressourcen ist.*
        
    * `RenderPass` (`Silk.NET.Vulkan`) – *Render-Pass-Konfiguration, an die die Pipeline gebunden wird.*
        
    * **VulkanGraphicsPipeline**
        
        * `ShaderModule` (`Silk.NET.Vulkan`) – *Kompilierte Shader-Module für Vertex- und Fragment-Processing.*
            
        * `VulkanVertexDescription` – *Liefert `VertexInputBindingDescription` und `VertexInputAttributeDescription` für das Vertex-Input-Layout.*
            
* **Klasseneigenschaften**:
    
    * `internal sealed unsafe` (Interne, finale Klasse mit ungemagerten native/Pointer-Operationen).
        

### ❓ Warum wurde diese Architektur entschieden?

Die Pipeline kapselt aktuell die Erstellung von PipelineLayout
und GraphicsPipeline in einem gemeinsamen Lebenszyklus.

Diese Kopplung vereinfacht die Initialisierung des Vulkan-Backends.
Langfristig kann das PipelineLayout als eigenständige Ressource
extrahiert werden, da mehrere Pipelines dasselbe Layout verwenden können.

* **Kapselung:** Verbirgt die komplexe, fehleranfällige Erstellung von Vulkan-`CreateInfo`-Strukturen und Pointer-Handhabungen vor höheren Systemschichten.
    
* **Ressourcensicherheit:** Bündelt Pipeline und Layout in einem Objekt, um über `IDisposable` eine geordnete Zerstörung auf dem GPU-Device zu gewährleisten.
    

### ❓ Fehlerverhalten?

Fehler bei den nativen API-Aufrufen zur Erstellung des Layouts oder der Pipeline werden abgefangen, geloggt und als Exception weitergegeben.

* **Layout-Erstellung fehlgeschlagen**: Wenn `vkApi.CreatePipelineLayout` kein `Result.Success` zurückgibt, wird ein Error geloggt und eine `InvalidOperationException` geworfen.
    
* **Pipeline-Erstellung fehlgeschlagen**: Wenn `vkApi.CreateGraphicsPipelines` kein `Result.Success` zurückgibt, wird ein Error geloggt und eine `InvalidOperationException` geworfen.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Beim Instanziieren führt der Konstruktor sequentiell zwei interne Hilfsmethoden aus: `CreatePipelineLayout()` erzeugt das native Layout-Handle über `vkApi.CreatePipelineLayout`. Anschließend konfiguriert `CreateGraphicsPipeline()` sämtliche Fixed-Function-Zustände (Input Assembly, Rasterization, Multisampling, Color Blending, Dynamic States), liest die Vertex-Beschreibungen aus `VulkanVertexDescription` und kompiliert die native Pipeline über `vkApi.CreateGraphicsPipelines`.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:**
    
    * Speichert `Vk`, `Device` und Referenzen intern.
        
    * Ruft `CreatePipelineLayout()` auf.
        
    * Ruft `CreateGraphicsPipeline()` auf.
        
2. **CreatePipelineLayout:**
    
    * Allokiert eine `PipelineLayoutCreateInfo`-Struktur.
        
    * Instanziiert das `PipelineLayout`-Handle über die Vulkan-API.
        
3. **CreateGraphicsPipeline:**
    
    * Konvertiert den Einstiegspunkt `"main"` via `SilkMarshal.StringToPtr`.
        
    * Bezieht `VertexInputBindingDescription` und `VertexInputAttributeDescription` aus `VulkanVertexDescription`.
        
    * Erstellt Shader-Stages für `VertexBit` und `FragmentBit`.
        
    * Stellt Fixed-Function-States ein:
        
        * Topology: `TriangleList`
            
        * Dynamic States: `Viewport`, `Scissor`
            
        * PolygonMode: `Fill`, CullMode: `BackBit`, FrontFace: `CounterClockwise`
            
        * MultisampleCount: `Count1Bit`
            
        * ColorWriteMask: RGBA
            
    * Erstellt das native Vulkan Pipeline Objekt aus bereits vorhandenen Shader Modules und Pipeline State Beschreibungen. Die tatsächliche GPU-spezifische Verarbeitung erfolgt intern durch den Vulkan-Treiber.
        
    * Gibt den gemarshalten Pointer für den Einstiegspunkt frei (`SilkMarshal.Free`).
        
4. **Dispose:**
    
    * Zerstört `Handle` via `vkApi.DestroyPipeline`, falls vorhanden (`Handle.Handle != 0`).
        
    * Zerstört `Layout` via `vkApi.DestroyPipelineLayout`, falls vorhanden (`Layout.Handle != 0`).
        
    * Setzt `Handle` und `Layout` auf `default`.
        
* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie kapselt GPU-Pipeline-Ressourcen für das Grafiksystem.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Erzeugung und Bindung des native Vulkan `PipelineLayout` und `Pipeline`-Handles.
        
    * Konfiguration der Fixed-Function-Hardwarezustände (Rasterizer, Color Blend, Input Assembly, Dynamic States).
        
    * Geordnete Freigabe der GPU-Handles über `Dispose`.
        
    * Verwaltung des Pipeline Handles
        
    * Verwaltung des PipelineLayout Handles
        
    * Übergabe der Pipeline-Konfiguration an Vulkan
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die Erstellung oder Verwaltung des `RenderPass` oder der `ShaderModule` (werden von außen übergeben).
        
    * Die Verwaltung von Descriptor-Sets, Push-Constants oder Uniform-Buffern (laut TODO-Kommentaren).
        
    * Das Zeichnen / Recording von Command Buffern.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `Vk vkApi`, `Device vkDevice`, `RenderPass renderPass`, `ShaderModule vertexShader`, `ShaderModule fragmentShader` im Konstruktor.
        
    * Layout-Informationen von `VulkanVertexDescription`.
        
* **Output**:
    
    * Public Properties `Handle` (`Pipeline`) und `Layout` (`PipelineLayout`).
        
* **Datenfluss**: Parameter fließen beim Aufruf des Konstruktors ein, werden in native Vulkan-`CreateInfo`-Strukturen konvertiert und an die GPU/Driver API weitergegeben. Die erzeugten Vulkan-Handles werden über die öffentlichen Properties bereitgestellt.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

* Befehle wie `stackalloc` und unmanaged Pointer werden verwendet, um temporäre Vulkan-Strukturen effizient an die native API zu übergeben.
    
* Die Pipeline-Erstellung findet normalerweise nur bei Initialisierung oder Pipeline-Wechseln statt und ist kein Laufzeit-Rendering-Hotpath.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Gültige Instanzen von `Vk`, `Device`, `RenderPass` sowie kompilierte `ShaderModule` für Vertex- und Fragment-Shader müssen vorhanden sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Nach erfolgreicher Konstruktion sind `Handle` und `Layout` gültige Vulkan-Ressourcen.
    
* **Invariante**: `Dispose()` setzt Handles nach Zerstörung sicher auf `default` zurück und verhindert Mehrfachzerstörung durch Überprüfung gegen `0`.
    

---

## 🩷 Cycle

Nicht relevant. Die Klasse implementiert keine Orchestrator- oder Engine-Lifecycle-Phasen.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den internen Ablauf der Erstellung der Vulkan Graphics Pipeline während der Instanziierung:

```mermaid
graph TD
    Init[Konstruktor Aufruf] --> Layout[CreatePipelineLayout]
    Layout --> LayoutNative[vkApi.CreatePipelineLayout]
    LayoutNative --> VertDesc[VulkanVertexDescription]
    VertDesc --> Pipeline[CreateGraphicsPipeline]
    Pipeline --> PipelineNative[vkApi.CreateGraphicsPipelines]
    PipelineNative --> Ready[Pipeline & Layout Einsatzbereit]
````

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
graph TD
    VulkanGraphicsPipeline .-> IDisposable
    
    VulkanGraphicsPipeline --> Vk[Silk.NET.Vulkan.Vk]
    VulkanGraphicsPipeline --> Device[Silk.NET.Vulkan.Device]
    VulkanGraphicsPipeline --> RenderPass[Silk.NET.Vulkan.RenderPass]
    VulkanGraphicsPipeline --> ShaderModule[Silk.NET.Vulkan.ShaderModule]
    
    VulkanGraphicsPipeline --> VulkanVertexDescription
    
    VulkanGraphicsPipeline --> Pipeline[Pipeline Handle]
    VulkanGraphicsPipeline --> PipelineLayout[PipelineLayout Handle]
```

* **Interfaces**:
    
    * `System.IDisposable`
        
* **Klassen / Strukturen**:
    
    * `Silk.NET.Vulkan.Vk`
        
    * `Silk.NET.Vulkan.Device`
        
    * `Silk.NET.Vulkan.RenderPass`
        
    * `Silk.NET.Vulkan.ShaderModule`
        
    * `Silk.NET.Vulkan.Pipeline`
        
    * `Silk.NET.Vulkan.PipelineLayout`
        
    * `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResource.VkVertex.VulkanVertexDescription`
        

---
