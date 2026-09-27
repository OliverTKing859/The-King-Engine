---
Datum: 01.08.2026
Status: Legacy
Architektur: 4.x
Ersetzt durch: "[[Graphics Layer (WIP)]]"
Siehe auch:
  - "[[VulkanRenderer]]"
  - "[[VulkanBackend]]"
  - "[[VulkanCommand]]"
  - "[[VulkanCore]]"
  - "[[VulkanDevice]]"
  - "[[VulkanPipeline]]"
  - "[[VulkanResource]]"
  - "[[VulkanSurface]]"
  - "[[VulkanSwapchainManager]]"
  - "[[VulkanSynchronization]]"
Tags:
  - Documentation
  - Infrastructure
  - Vulkan
---

> [!warning] Legacy Architecture 4.x
> `VulkanRendererResources` wurde im aktiven Graphics-Pfad entfernt. Diese Seite ist nur eine historische Architecture-4.x-Referenz; siehe [[Graphics Layer (WIP)]].

# 🧱 VulkanRendererResources

Die Klasse `VulkanRendererResources` bildet einen zentralen Referenzcontainer für die bereits initialisierten Vulkan-Subsysteme, welche für den Aufbau und Betrieb des `VulkanRenderer` benötigt werden.

Sie bündelt zusammengehörige Backend-Komponenten wie Device-Kontext, Swapchain, Command-System, Synchronisation, Pipeline und Scene-Ressourcen.

Die Klasse besitzt keine eigene Vulkan-Logik und übernimmt keine Erstellung oder Zerstörung von Ressourcen. Sie speichert ausschließlich Referenzen auf bereits verwaltete Systeme und stellt diese gesammelt für die Renderer-Komposition bereit.

---

# 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespace**:
    
    * **Implementierung**: `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkRender.VkRendererResources`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als zentraler Übergabepunkt zwischen der Vulkan-Initialisierung und dem Renderer.

Sie verhindert, dass der Renderer-Konstruktor eine große Anzahl einzelner Vulkan-Abhängigkeiten aus verschiedenen Initialisierungsschritten direkt verwalten muss.

Dadurch werden die benötigten Renderer-Abhängigkeiten logisch gruppiert und können geschlossen an die Rendering-Schicht übergeben werden.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * Keine Schnittstellen implementiert.
        

* **Klasseneigenschaften**:

    * `internal`
        
        * Die Klasse ist ausschließlich innerhalb des Vulkan-Infrastruktur-Layers verfügbar.
        
    * `sealed`
        
        * Die Klasse kann nicht vererbt werden.
            
* **Verwendete Klassen / Komponenten**:
    
    * `VulkanDeviceContext`
        
        * Stellt Vulkan Instance-, Loader- und Debug-Kontext bereit.
            
    * `VulkanSurface`
        
        * Repräsentiert die Verbindung zwischen Vulkan und dem nativen Fenstersystem.
            
    * `VulkanPhysicalLogicalDevice`
        
        * Verwaltet die Auswahl des physischen Gerätes sowie das logische Vulkan Device.
            
    * `VulkanSwapchainManager`
        
        * Verwaltet Swapchain-Lifecycle, Präsentationsressourcen und abhängige Render-Ziele.
            
    * `VulkanCommandPool`
        
        * Verwaltet die Speicherverwaltung und Erstellung von Vulkan Command Buffers.
            
    * `VulkanCommandBuffer`
        
        * Stellt Command Buffer für die Frame-Aufzeichnung bereit.
            
    * `VulkanCommandRecorder`
        
        * Kapselt das Aufzeichnen von Vulkan Render-Kommandos.
            
    * `VulkanSynchronization`
        
        * Verwaltet Fences und Semaphoren für die CPU-GPU Synchronisation.
            
    * `VulkanGraphicsPipeline`
        
        * Stellt die aktive Graphics Pipeline Konfiguration bereit.
            
    * `VulkanScene`
        
        * Liefert Renderdaten und Geometrie-Ressourcen für den Renderer.
            

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur wurde gewählt, um die Komposition des Vulkan-Renderers von der eigentlichen Vulkan-Initialisierung zu trennen.

Der Renderer benötigt viele voneinander abhängige Subsysteme, soll aber nicht für deren Erstellung oder Verwaltung verantwortlich sein.

**Gründe für dieses Design:**

* **Kapselung:**
    
    * Initialisierte Vulkan-Systeme werden gesammelt übergeben, ohne dass der Renderer deren Erzeugung kennen muss.
        
* **Dependency Injection:**
    
    * Abhängigkeiten werden explizit über den Konstruktor bereitgestellt.
        
* **Trennung der Verantwortlichkeiten:**
    
    * Ressourcen-Erzeugung bleibt bei den jeweiligen Besitzerklassen.
        
* **Keine Ownership-Verletzung:**
    
    * `VulkanRendererResources` besitzt keine Lebenszeitverantwortung für enthaltene Vulkan-Ressourcen.
        

**Architekturgrenze:**

Die Klasse darf nicht zu einem allgemeinen Zugriffspunkt für alle Vulkan-Systeme werden. Neue Ressourcen sollten nur hinzugefügt werden, wenn sie tatsächlich Bestandteil der Renderer-Komposition sind.

### ❓ Fehlerverhalten?

Im bereitgestellten Quellcode existiert keine explizite Fehlerbehandlung.

Die Klasse validiert keine übergebenen Abhängigkeiten.

Fehler durch ungültige oder `null`-Referenzen werden erst bei Verwendung der gespeicherten Ressourcen in nachgelagerten Klassen sichtbar.

---

# ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`VulkanRendererResources` speichert die über den Konstruktor erhaltenen Vulkan-Systemreferenzen in unveränderlichen Properties.

Nach der Erstellung dient sie als Datenstruktur, welche die benötigten Renderer-Abhängigkeiten zusammenfasst.

Die Klasse führt keine eigenen Operationen auf den enthaltenen Ressourcen aus.

### ❓ Welche Prozesse führt sie aus?

1. **Dependency Aggregation:**
    
    * Nimmt initialisierte Vulkan-Komponenten über den Konstruktor entgegen.
        
2. **Referenzspeicherung:**
    
    * Speichert diese Komponenten in öffentlich lesbaren Properties.
        
3. **Bereitstellung:**
    
    * Ermöglicht anderen Klassen den Zugriff auf die benötigten Renderer-Systeme.
          
* **Was darf sie nicht tätigen?**
    
    * Keine Erstellung von Vulkan-Ressourcen.
        
    * Keine Freigabe (`Dispose`) von Vulkan-Ressourcen.
        
    * Keine Synchronisationslogik.
        
    * Keine Rendering-Kommandos.
        
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**
    

Sie übernimmt ausschließlich eine unterstützende Aufgabe für den Renderer.

Sie führt keine eigene Systemlogik aus.

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für:**
    
    * Gruppierung zusammengehöriger Vulkan-Renderer-Abhängigkeiten.
        
    * Übergabe bereits initialisierter Systeme.
        
    * Bereitstellung eines gemeinsamen Zugriffspunktes während der Renderer-Komposition.
        
* **Ausdrücklich nicht verantwortlich für:**
    
    * Erzeugung von Vulkan Instance, Device oder Swapchain.
        
    * Verwaltung der Ressourcen-Lebensdauer.
        
    * Rendering-Ausführung.
        
    * Command Recording.
        
    * GPU Synchronisation.
        
* **Welche Aufgaben gehören bewusst anderen Klassen?**
    
    * `VulkanPhysicalLogicalDevice`
        
        * Device-Erstellung und Queue-Verwaltung.
            
    * `VulkanSwapchainManager`
        
        * Swapchain-Lifecycle.
            
    * `VulkanCommandBuffer`
          
        * Command Buffer Verwaltung.
            
    * `VulkanSynchronization`
        
        * Fence- und Semaphore-Verwaltung.
            
    * `VulkanRenderer`
        
        * Frame-Orchestrierung.
            

### ❓ Welche IO-Daten (`Input & Output`) Daten fließen durch?

* **Input:**
    
    * Bereits initialisierte Vulkan-Subsysteme aus der Backend-Initialisierung.
        
* **Output:**
    
    * Referenzen auf Vulkan-Systemkomponenten über Properties.
        
* **Datenfluss:**
    
    * Die Initialisierungsphase erstellt einzelne Vulkan-Systeme.
        

Diese werden anschließend gesammelt an `VulkanRendererResources` übergeben.

Der Renderer erhält anschließend diesen Container und verwendet die enthaltenen Systeme für die Frame-Ausführung.

---

# ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Nicht Thread-Safe.**

Die Klasse besitzt keine Synchronisation und verändert nach der Konstruktion keine Daten.

Da ausschließlich Referenzen gelesen werden, entsteht normalerweise kein eigener Thread-Zugriff.

### ❓ Hat es besondere Performance Regeln?

Die Klasse erzeugt keine zusätzlichen Vulkan-Ressourcen und führt keine Laufzeitoperationen aus.

Der Zugriff auf Properties besteht ausschließlich aus Referenzzugriffen.

### ❓ Gibt es bestimmte Voraussetzungen?

* Alle übergebenen Vulkan-Systeme müssen bereits vollständig initialisiert sein.
    
* Die Lebensdauer der enthaltenen Ressourcen muss länger sein als die Verwendung durch den Renderer.
    
* Die Reihenfolge der Vulkan-Initialisierung muss bereits durch vorherige Systeme garantiert sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* Die Properties repräsentieren immer die beim Erstellen übergebenen Instanzen.
    
* Die Klasse verändert keine enthaltenen Ressourcen.
    
* Die Klasse besitzt keine Ownership über native Vulkan Handles.
    

---

# 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Klasse besitzt keinen eigenen Runtime-Cycle.

Sie existiert ausschließlich während der Kompositions- und Initialisierungsphase des Renderer-Systems.

Relevante Phase:

1. `Create`
    
2. `Wired`
    
3. `Runtime`
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie stellt nach der Erstellung die Verbindung zwischen Vulkan-Backend-Systemen und Renderer her.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wenn die Klasse nicht erstellt oder nicht korrekt befüllt wird, fehlen dem Renderer benötigte Vulkan-Abhängigkeiten.

Die Renderer-Initialisierung kann dadurch nicht abgeschlossen werden.

---

# 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

```mermaid
graph TD

    VulkanInitialization[Vulkan Backend Initialization]

    VulkanInitialization -->|erstellt| Resources[VulkanRendererResources]

    Resources -->|liefert| Device[VulkanPhysicalLogicalDevice]
    Resources -->|liefert| Swapchain[VulkanSwapchainManager]
    Resources -->|liefert| Command[VulkanCommand System]
    Resources -->|liefert| Pipeline[VulkanGraphicsPipeline]
    Resources -->|liefert| Sync[VulkanSynchronization]
    Resources -->|liefert| Scene[VulkanScene]

    Resources -->|übergibt Abhängigkeiten| Renderer[VulkanRenderer]
```

### ❓ Was beschreibt das Diagramm?

Das Diagramm beschreibt den Datenfluss der initialisierten Vulkan-Systeme.

`VulkanRendererResources` erstellt keine Systeme, sondern verbindet bestehende Systeme mit dem Renderer.

# 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

* **Renderer:**
      
    * `VulkanRenderer`
          
* **Device:**
      
    * `VulkanDeviceContext`
          
    * `VulkanPhysicalLogicalDevice`
          
* **Swapchain:**
      
    * `VulkanSwapchainManager`
          
* **Command System:**
      
    * `VulkanCommandPool`
          
    * `VulkanCommandBuffer`
          
    * `VulkanCommandRecorder`
          
* **Rendering:**
      
    * `VulkanGraphicsPipeline`
          
    * `VulkanScene`
          
* **Synchronization:**
      
    * `VulkanSynchronization`
          

---
