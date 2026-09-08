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

# 🌋 Vulkan Geometry System (`VkResource`)

Die Komponentengruppe rund um `VulkanVertexBuffer`, `VulkanMesh`, `VulkanScene`, `Vertex` und `VulkanVertexDescription` bildet die grundlegende Daten- und Ressourcenverwaltung für 2D-Geometrie innerhalb des Vulkan-Renderers der TKingEngine. Sie ist verantwortlich für das Speicher-Layout, die Puffer-Allokation auf GPU/Host-Ebene, die Bereitstellung von Input-Bindings für Shading-Pipelines sowie die Kapselung von Szenen-Geometrie.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure` (Abstraktionen teilweise in `Abstractions`)
    
* **Namespace**: 
    
    * **Schnittstellen / Datenstrukturen**: `TKingEngine.Abstractions.Infrastructure.Graphics`
        
    * **Implementierung VertexBuffer**: `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResource.VkVertexBuffer`
        
    * **Implementierung VertexDescription**: `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResource.VkVertex`
        
    * **Implementierung Mesh**: `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResource.VkMesh`
        
    * **Implementierung Scene**: `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResource.VkScene`
        

### ❓ Warum existiert diese Klasse?

Das Geometry System stellt die Verbindung zwischen Engine-Geometriedaten und der Vulkan Rendering Pipeline her.

Es ist verantwortlich für:

* Definition GPU-kompatibler Vertex Layouts

* Erstellung und Verwaltung nativer Vulkan Buffer Ressourcen

* Upload von Vertexdaten in GPU erreichbaren Speicher

* Bereitstellung von Vertex Input Beschreibungen für Pipeline States

Die aktuelle Implementierung nutzt vereinfachte Host-Visible Speichertransfers. Eine spätere Erweiterung mit Staging Buffern und Device Local Memory ist vorgesehen.

* **`Vertex`**: Stellt das interoperable C#-Speicher-Layout (Position + Farbe) für GPU-Buffer bereit.
    
* **`VulkanVertexBuffer`**: Verwaltet einen nativen Vulkan Buffer inklusive zugehöriger DeviceMemory-Allokation. Die aktuelle Implementierung verwendet Host-Visible Speicher für direkte CPU Uploads.
    
* **`VulkanVertexDescription`**: Übersetzungsschicht zwischen dem C#-`Vertex`-Layout und den Vulkan-Pipeline-Binding/Attribute-Beschreibungen (SPIR-V Shader-Locations).
    
* **`VulkanMesh`**: Kapselung von `VulkanVertexBuffer` zusammen mit Render-Parametern (z. B. `VertexCount`) für Zeichenaufrufe.
    
* **`VulkanScene`**: Szenen-Container zur Initialisierung und Verwaltung von Test- oder Laufzeit-Geometrien (z. B. Standard-Dreieck).
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IDisposable` – *Implementiert von `VulkanVertexBuffer`, `VulkanMesh` und `VulkanScene` für die explizite Freigabe nativer Ressourcen.*
        
* **Klasseneigenschaften**:
    
    * `Vertex` – `struct` mit `[StructLayout(LayoutKind.Sequential)]`.
        
    * `VulkanVertexBuffer` – `sealed unsafe class`, implementiert `IDisposable`.
        
    * `VulkanVertexDescription` – `static class`.
        
    * `VulkanMesh` – `sealed class`, implementiert `IDisposable`.
        
    * `VulkanScene` – `sealed class`, implementiert `IDisposable`.
        
* **Abhängigkeiten**:
    
    * `Vertex` nutzt `Vec2D` und `Vec3D` (aus `TKingEngine.Mathematics.Albredo`).
        
    * `VulkanVertexBuffer` benötigt `Silk.NET.Vulkan.Vk`, `Device` und `PhysicalDevice`.
        
    * `VulkanMesh` hält eine Referenz auf `VulkanVertexBuffer`.
        
    * `VulkanScene` instanziiert `VulkanVertexBuffer` und aggregiert `VulkanMesh`.
        

### ❓ Warum wurde diese Architektur entschieden?

* **Deterministischer Daten-Upload**: `Vertex` erzwingt sequentielles Layout (`LayoutKind.Sequential`), sodass C#-Arrays ohne Transformation direkt per Zeiger in GPU-Mapped-Memory kopiert werden können.
    
* **Entkopplung der Pipeline-Beschreibung**: `VulkanVertexDescription` berechnet Strides und Offsets automatisch per `Marshal.SizeOf` und `Marshal.OffsetOf`, wodurch Layout-Änderungen an `Vertex` sich automatisch im Pipeline-State widerspiegeln.
    
* **Kapselung von Native Handles**: Low-Level-Vulkan-Aufrufe zur Buffer-Erstellung und Speichertyp-Suche sind vollständig innerhalb von `VulkanVertexBuffer` verborgen.
    

Die aktuelle Struktur trennt bereits zwischen Datenbeschreibung (`Vertex`), Pipeline Mapping (`VulkanVertexDescription`) und Ressourcenverwaltung (`VulkanVertexBuffer`).

Diese Trennung ermöglicht später eine Erweiterung um:

* Staging Buffer
    
* Device Local Allocation
    
* Index Buffer
    
* Mesh Streaming
    
* Material Systeme
    

### ❓ Fehlerverhalten?

* **`VulkanVertexBuffer`**:
    
    * Wirft `InvalidOperationException`, wenn `vkApi.CreateBuffer` fehlschlägt.
        
    * Wirft `InvalidOperationException`, wenn `FindMemoryType` keinen passenden Speicherindex findet.
        
    * Wirft `InvalidOperationException`, wenn `vkApi.AllocateMemory` fehlschlägt.
        
    * Wirft `InvalidOperationException`, wenn `vkApi.MapMemory` fehlschlägt.
        
    * Exceptions behandeln den Fehler intern nicht, sondern protokollieren ihn über `ILogger` und geben ihn an den Aufrufer weiter.
        
* **`VulkanMesh`**:
    
    * Wirft `ArgumentNullException`, wenn `vertexBuffer` `null` ist.
        
* **`VulkanScene`**:
    
    * Reicht Fehler bei der Buffer-Erstellung (`VulkanVertexBuffer`) an den Aufrufer weiter.
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

* **`Vertex`**: Dient als reines Blit-fähiges Speicherpaket aus 2D-Positionsvektor und 3D-Farbvektor.
    
* **`VulkanVertexBuffer`**: 
    
    1. Berechnet die Gesamtgröße `Size = vertices.Length * sizeof(Vertex)`.
        
    2. Erstellt einen Vulkan-Buffer (`BufferUsageFlags.VertexBufferBit`).
        
    3. Ermittelt Speicheranforderungen (`GetBufferMemoryRequirements`) und sucht passenden Host-Visible/Host-Coherent Speichertyp (`FindMemoryType`).
        
    4. Allokiert GPU-Speicher (`AllocateMemory`) und bindet ihn an den Buffer (`BindBufferMemory`).
        
    5. Mappt den Speicher (`MapMemory`), kopiert die Vertices per Span (`vertices.CopyTo(span)`) und unmappt ihn direkt wieder (`UnmapMemory`).
        

* **`VulkanVertexDescription`**: 
    
    * `GetBindingDescription()` liefert Stride (`sizeof(Vertex)`) und Input-Rate (`VertexInputRate.Vertex`) für Binding 0.
        
    * `GetAttributeDescriptions()` liefert 2 Attributes (Location 0: Position als `R32G32Sfloat`, Location 1: Color als `R32G32B32Sfloat`).
        
* **`VulkanMesh`**: Speichert die Referenz auf den geallokierten Puffer und hält die Anzahl der zu zeichnenden Vertices (`VertexCount`).
    
* **`VulkanScene`**: Erstellt beim Aufruf ein temporäres Vertex-Array (RGB-Testdreieck), erzeugt dafür einen `VulkanVertexBuffer` und verpackt diesen in eine `TriangleMesh`-Instanz.
    

### ❓ Welche Prozesse führt sie aus?

1. **Struktur-Setup**: Definieren von 2D-Position und RGB-Farbe.
    
2. **Pipeline-Layout-Auflösung**: Generieren der Binding- und Attribute-Beschreibungen für den Vulkan-Pipeline-State.
    
3. **Puffer-Allokation & Mapping**: Anlegen von Vulkan-Buffermemory und direktes Kopieren der Vertex-Daten über Zeiger-Spans.
    
4. **Szenen-Zusammensetzung**: Verknüpfung von Puffer, Mesh und Szene.
    
5. **Resource Teardown**: Zerstörung von Buffern und Freigabe von Speicher im `Dispose`.
    
* **Was darf sie nicht tätigen?**:
    
    * Sie führt keine Zeichenbefehle (`vkCmdDraw`) selbst aus.
        
    * Sie verwaltet (aktuell) keine Index-Puffer, Staging-Puffer oder Texturen/Materialien.
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie verwalter Ressourcen für das übergeordnete Vulkan-Render-System.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Korrektes C#-Speicher-Layout für Shader-Inputs.
        
    * Sicheres Erstellen, Mappen, Kopieren und Zerstören von Vulkan-Buffer-Ressourcen.
        
    * Zuordnung von Offsets und Formaten für SPIR-V Locations.
        
    * Verwaltung der Lebensdauer des zugrunde liegenden Speicherblocks.
        
    * **`VulkanScene`**: Verwaltet aktuell Referenzen auf renderbare Geometrien. Die Erstellung von Ressourcen sollte langfristig durch Loader oder Resource Manager erfolgen.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Command-Buffer-Aufzeichnung oder Command-Submit.
        
    * Dynamic Mesh Streaming oder Staging-Buffer-Transfers (laut Quellcode-Kommentaren aktuell noch nicht implementiert).
        
    * Synchronisation von Frame-In-Flight-Ressourcen.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `ReadOnlySpan<Vertex>` bei der Erstellung des `VulkanVertexBuffer`.
        
    * Low-Level-Vulkan-Handles (`Vk`, `Device`, `PhysicalDevice`).
        
* **Output**:
    
    * Native Vulkan-Handles: `Buffer` und `DeviceMemory`.
        
    * Pipeline-Konfigurations-Structs: `VertexInputBindingDescription` und `VertexInputAttributeDescription[]`.
        
* **Datenfluss**: `Vertex[]` Arrays fließen in `VulkanScene` -> werden an `VulkanVertexBuffer` übergeben -> über `MapMemory` in unmanaged GPU-Speicher kopiert -> von `VulkanMesh` gehalten -> über `VulkanVertexDescription` an Shader-Locations gemappt.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Nicht Thread-Safe**. Die Erstellung, Verwendung und Entsorgung von Vulkan-Ressourcen muss deterministisch auf dem entsprechenden Haupt-/Render-Thread erfolgen.
    

### ❓ Hat es besondere Performance Regeln?

* Das Speichermodell nutzt `HostVisibleBit | HostCoherentBit` für vereinfachte synchrone Transfers bei der Erstellung.
    
* Der Speicher wird direkt beim Erstellen gemappt und sofort nach dem Kopieren wieder ungemappt.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Gültige Vulkan API-Bindings (`Vk`), ein funktionierendes `Device` und ein `PhysicalDevice` sind zwingende Voraussetzung für `VulkanVertexBuffer` und `VulkanScene`.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: `VulkanVertexBuffer.Size` entspricht immer exakt `vertices.Length * sizeof(Vertex)`.
    
* **Garantie**: `Dispose()` ist idempotent (kann mehrfach ohne Fehler aufgerufen werden) dank `isDisposed`-Checks.
    
* **Garantie**: `VulkanMesh` garantiert, dass `VertexBuffer` niemals `null` ist.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Klassen nehmen nicht direkt an den Engine-Orchestrator- oder Loop-Phasen teil, folgen aber dem Ressourcen-Lebenszyklus:

1. **Initialization / Construction**: Allokation & Memory Mapping (`VulkanVertexBuffer`, `VulkanScene`).
    
2. **Runtime / Render Use**: Bereitstellung von `Buffer`-Handle und `VertexCount` für Zeichnen.
    
3. **Dispose**: Geordnete Freigabe (`DestroyBuffer`, `FreeMemory`).
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Hält GPU-Ressourcen während der Laufzeit valide und stellt sicher, dass beim Beenden keine GPU-Speicherlecks entstehen.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird `Dispose()` nicht aufgerufen, bleiben native Vulkan-Buffer-Handles und GPU-Speicherslots allokiert, was zu Vulkan-Memory-Lecks führt.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den Datenfluss von C#-Strukturen bis zum GPU-Buffer:

```mermaid
graph TD
    CPUData[Vertex Data]
    CPUData --> Buffer[VulkanVertexBuffer]
    
    Buffer --> Mesh[VulkanMesh]
    
    Mesh --> Scene[VulkanScene]
    
    Vertex[Vertex Layout]
    Vertex --> Description[VulkanVertexDescription]
    
    Description --> Pipeline[Vulkan Pipeline State]
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    subgraph Data & Layout
        Vertex[Vertex Struct] .->|Format & Offsets| VkDesc[VulkanVertexDescription]
    end

    subgraph Resource Management
        VkDesc -->|Verwendet SizeOf| VkBuffer[VulkanVertexBuffer]
        VkBuffer ==>|Implementiert| IDisp1[IDisposable]
        VkBuffer -->|Wrappt| VulkanBuffer[Silk.NET.Vulkan.Buffer]
        VkBuffer -->|Wrappt| VulkanMem[Silk.NET.Vulkan.DeviceMemory]
    end

    subgraph Geometry Hierarchy
        VkBuffer -->|Eingebettet in| VkMesh[VulkanMesh]
        VkMesh ==>|Implementiert| IDisp2[IDisposable]
        VkMesh -->|Aggregiert in| VkScene[VulkanScene]
        VkScene ==>|Implementiert| IDisp3[IDisposable]
    end

```

* **Strukturen & Types**:
    
    * `Vertex`
        
    * `Vec2D`
        
    * `Vec3D`
        

* **Vulkan Resource Wrapper**:
    
    * `VulkanVertexBuffer`
        
    * `VulkanVertexDescription`
        
    * `VulkanMesh`
        
    * `VulkanScene`
        

* **Schnittstellen**:
    
    * `System.IDisposable`
        

* **Externe Frameworks / Libraries**:
    
    * `Silk.NET.Vulkan` (`Buffer`, `DeviceMemory`, `Device`, `PhysicalDevice`, `Vk`)
        

---
