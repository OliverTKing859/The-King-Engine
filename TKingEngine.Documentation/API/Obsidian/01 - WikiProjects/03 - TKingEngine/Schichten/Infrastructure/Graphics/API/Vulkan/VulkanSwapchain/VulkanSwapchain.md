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
  - "[[VulkanSwapchainManager]]"
  - "[[VulkanSynchronization]]"
Tags:
  - Documentation
  - Infrastructure
  - Vulkan
  - Swapchain
---

> [!warning] Legacy Architecture 4.x
> Diese Seite verwendet die entfernten Infrastructure-Pfade und ist nur eine historische Referenz. Der aktive Code liegt unter `TKingEngine.Graphics/Vulkan`; siehe [[Graphics Layer (WIP)]].

# 🌋 Vulkan-Swapchain-Infrastruktur

Die Komponente `VulkanSwapchain` bildet gemeinsam mit der Struktur `SwapchainBuildInfo` und der Klasse `VulkanFrameBuffer` das funktionale Rückgrat der Grafik-Präsentationsschnittstelle innerhalb der **TKingEngine**. Sie kapselt die native Vulkan-Swapchain-Technik und stellt die notwendigen Render- und Frame-Puffer bereit.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespace**:
    
    * **Implementierung**: `TKingEngine.Infrastructure.Graphics.API.Vulkan.VKSwapchain.VkSwapchain`
        

### ❓ Warum existiert diese Klasse?

* Die Klasse existiert als dedizierte Kapselung für die nativen Vulkan-Swapchain-Ressourcen (`VkSwapchainKHR`) und die direkt hiervon abhängigen Grafikressourcen wie Swapchain-Bilder (`Image`), Bildeinstellungen (`ImageView`), Render Pass und Framebuffer. Sie sorgt für eine strikte Ressourchentrennung, verwaltet die nativen Swapchain-Bilder (`Image`), die zugehörigen Bildansichten (`ImageView`), den Render Pass sowie die Framebuffer.
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klasseneigenschaften**:
    
    * `VulkanSwapchain` ist als `internal sealed unsafe class` definiert.
        
    * `VulkanFrameBuffer` ist als `internal sealed unsafe class` definiert.
        
    * `SwapchainBuildInfo` ist als `internal readonly struct` definiert.
        
* **Verträge / Schnittstellen / Abstraktionen**:
    
    * `VulkanFrameBuffer` .-> `IDisposable`
        
* **Klassenbeziehungen**:
    
    * `VulkanSwapchain` besitzt eine temporäre Referenz auf `SwapchainBuildInfo` während des Erstellungsprozesses.
        
    * `VulkanSwapchain` besitzt Instanzen von `VulkanRenderPass` und `VulkanFrameBuffer`.
        
    * `VulkanSwapchain` wird vom `VulkanSwapchainManager` instanziiert und gesteuert.
          
    * `VulkanSwapchain` speichert die zuletzt verwendete `SwapchainBuildInfo` als interne Konfiguration für die aktuelle Swapchain-Instanz.
        

### ❓ Warum wurde diese Architektur entschieden?

* **Zwecktrennung (Separation of Concerns)**:
    
    * Die Aufteilung stellt sicher, dass die Swapchain-Ressourcen (`VulkanSwapchain`) selbst keine Logik zur Resize-Erkennung oder Timing-Berechnung enthalten müssen, da dies die Aufgabe des `VulkanSwapchainManager` ist.
    
* **Kopplungsminimierung**:
    
    * `SwapchainBuildInfo` dient als reines Wertobjekt (Transferobjekt). Es transportiert auf sichere Weise Konfigurationen wie Oberflächeneigenschaften und Formatoptionen, ohne langlebige Referenzen auf übergeordnete Klassen zu halten.
        
* **Ressourcenhierarchie**:
    
    * Da Framebuffer und Render-Pass untrennbar an die spezifischen Bildformate und die Größe der Swapchain gekoppelt sind, werden sie direkt von `VulkanSwapchain` instanziiert und überwacht.
        
* **Alternative (Verworfen)**:
    
    * Eine monolithische Swapchain-Implementierung, die Resize-Erkennung, Lifecycle und Ressourcenerstellung in einer einzigen Klasse vereint. Dies wurde verworfen, um das SRP (Single Responsibility Principle) einzuhalten und die Wartbarkeit sicherzustellen.
        

### ❓ Fehlerverhalten?

* Sollte die Erstellung von Vulkan-Ressourcen (z. B. Erstellen der Swapchain, Abfragen der Treiberbilder oder Erzeugen von Image-Views) fehlschlagen, wird der Fehler im Protokoll aufgezeichnet.
    
* Umgehend nach der Protokollierung wird eine `InvalidOperationException` geworfen.
    
* Fehler werden nicht verdeckt verarbeitet, sondern direkt nach oben an den Aufrufer (in der Regel `VulkanSwapchainManager`) weitergegeben, um unvollständige Rendering-Zustände im System zu verhindern.
    
* Ebenso führen Fehler bei der Erstellung von RenderPasses oder Framebuffern unmittelbar zu einer `InvalidOperationException`, um inkonsistente GPU-Ressourcenzustände zu verhindern.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

* Die Klasse verwendet die Konfiguration in `SwapchainBuildInfo`, um ein optimales Bildformat (bevorzugt SDR `B8G8R8A8Unorm` oder HDR `R16G16B16A16Sfloat`) und einen Präsentationsmodus (bevorzugt `MailboxKhr`) zu ermitteln. Daraufhin wird das native `SwapchainKHR`-Handle erzeugt, die Treiberbilder abgerufen (`RetrieveSwapchainImages`), 2D-Image-Views erstellt (`CreateImageViews`) und ein passender Render-Pass sowie die eigentlichen Framebuffer (`VulkanFrameBuffer`) zugewiesen.
    
* Wenn eine dieser Erstellungsaufgaben nicht erfolgreich durchgeführt wird, kann kein Bildschirmpuffer hergeleitet werden, was den weiteren Rendering-Prozess blockiert und zum Programmabbruch führt.
    
* Die Klasse bevorzugt aktuell das SDR-Format `B8G8R8A8Unorm`. Eine HDR-Auswahlroutine (`ChooseSurfaceFormatWithHDR`) ist bereits vorhanden, wird derzeit jedoch noch nicht verwendet.
    

### ❓ Welche Prozesse führt sie aus?

* **Build**:
    
    * Führt die gesamte Pipeline aus: `CreateSwapchain`, `RetrieveSwapchainImages()`, `CreateImageViews`, `CreateRenderPass` und `CreateFrameBuffer`.
        
* **Destroy**:
    
    * Gibt alle Ressourcen kontrolliert frei: Zerstört die Framebuffer (`VulkanFrameBuffer`), den Render Pass (`VulkanRenderPass`), alle native `ImageView` Handles und das SwapchainHandle (`SwapchainKHR`) über die Vulkan-API, gefolgt von einem Zustandsreset (`ResetState`).
        
* **Zuständigkeitsgrenzen**:
    
    * Sie führt diese Aufgaben ausschließlich für ihre eigenen Ressourcen aus und delegiert die Berechnungen an den übergeordneten Manager.
        
    * Sie darf keine eigenmächtige Größenänderung anstoßen oder das Rendern stoppen.
        

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Besitz und Kapselung des nativen `SwapchainKHR`-Handles.
        
    * Konstruktion und Bereitstellung der abhängigen Ressourcen (`Image[]`, `ImageView[]`, `VulkanRenderPass`, `VulkanFrameBuffer`).
        
    * Auswahl des passenden Oberflächenformats und Präsentationsmodus anhand der Treiberfähigkeiten.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die Bestimmung des präzisen Zeitpunkts einer Modul- oder Fenster-Größenänderung.
        
    * Die Registrierung im globalen Engine-Orchestrator oder der Hauptschleife (Engine Loop).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `SwapchainBuildInfo` (mit `SurfaceKHR`, `SurfaceCapabilitiesKHR`, Format- und Mode-Arrays sowie Queue-Family-Indizes).
        
* **Output**:
    
    * Native Handles: `SwapchainKHR` (Handle), `Image[]` (Images), `ImageView[]` (ImageViews), `Extent2D` (Extent), `Format` (ImageFormat).
        
    * Gekapselte Ressourcenzustände: `VulkanRenderPass` und `VulkanFrameBuffer`.
        
* **Datenfluss**:
    
    * Die Parameter des OS-Fensters und der Grafikhardware fließen als `SwapchainBuildInfo` in die Methode `Build` hinein. Diese erzeugt und verknüpft die nativen Vulkan-Komponenten und gibt die resultierenden Bildpuffer und Formate für nachgelagerte Render-Operationen frei.
        

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe (Nicht thread-sicher)**:
    
* Alle Methoden (insbesondere `Build` und `Destroy`) müssen synchron und exklusiv auf dem Haupt- oder Hauptrenderingthread aufgerufen werden.
    
* **Begründung**:
    
    * Vulkan-Ressourcentransformationen und Treiber-Interaktionen erzwingen deterministische, serielle Aufrufe, um unvorhersehbare Race-Conditions auf GPU-Ebene zu vermeiden.
        

### ❓ Hat es besondere Performance Regeln?

* Da das Erzeugen und Zerstören nativer Swapchains und Framebuffer signifikante API-Overheads verursacht, wird dieser Prozess (über `Build`) streng auf Resize-Ereignisse oder Moduswechsel limitiert. Im regulären Frame-Loop greift die Pipeline ohne Allokationskosten auf die gecachten Puffer zu.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Ein voll initialisiertes logisches Gerät (`Device`), die geladene Vulkan-API (`Vk`), die Erweiterung (`KhrSwapchain`) sowie ein valides Betriebssystem-Fenster-Surface (`SurfaceKHR`).
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**:
    
    * Die Anzahl der registrierten Framebuffer ist immer identisch mit der Anzahl der erfolgreich bezogenen Swapchain-Bilder vom Grafiktreiber.
        
    * `Extent` befindet sich immer strikt innerhalb der zulässigen Limits von `MinImageExtent` und `MaxImageExtent` der Oberflächenkapazitäten.
        
    * Nach dem Aufruf von `Destroy` bleibt kein einziges natives Handle offen (Vermeidung von Speicherlecks im Videospeicher).
        
    * Der Code garantiert zusätzlich:
        
        * Handle wird auf `default`
              
        * Images werden geleert
              
        * ImageViews werden geleert
              
        * Format wird zurückgesetzt
              
        * Extent wird zurückgesetzt
              

über

```
ResetState()
```

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* Die Klasse nimmt an keiner direkten Orchestrierungs-Phase selbstständig teil, sondern wird über den externen Lifecycle-Manager gesteuert:
    
    1. `Initialization` (Zuweisung der Geräte-Abhängigkeiten im Konstruktor)
        
    2. `Build` (Konstruktion nativer Handles auf Befehl des Managers)
        
    3. `Runtime` (Präsentation und Rendering-Zugriff auf die Framebuffer)
        
    4. `Destroy` / `Dispose` (Teardown der Puffer bei Resize oder Engine Shutdown)
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

* Sie übersetzt Steuerbefehle des Managers in kontrollierte Treiberoperationen, um zu jedem Zeitpunkt das passende Zeichenziel bereitzustellen oder freizugeben.
    

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

* Ohne die `Build`-Phase existieren keine Buffersysteme, was zum sofortigen Absturz des Render-Systems führt. Ohne die `Destroy`-Phase kommt es zu schwerwiegenden GPU-Ressourcenleaks bei jeder Fenster-Größenänderung.
    

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

* Das Diagramm beschreibt den sequentiellen Ablauf der Pipeline zur Bildschirmerzeugung, angefangen bei den OS-Informationen bis hin zur Framebufferbereitschaft.
    

`SwapchainBuildInfo` ➔ `CreateSwapchain` ➔ `RetrieveSwapchainImages` ➔ `CreateImageViews` ➔ `CreateRenderPass` ➔ `CreateFrameBuffer`

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
Manager["VulkanSwapchainManager"] -->|"erzeugt & steuert"| Swapchain["VulkanSwapchain"]
Info["SwapchainBuildInfo"] .->|"Konfigurations-Input"| Swapchain

Swapchain ==>|"erstellt / besitzt"| RenderPass["VulkanRenderPass"]
Swapchain ==>|"erstellt / besitzt"| FrameBuffer["VulkanFrameBuffer"]

FrameBuffer -->|"bindet"| RenderPass
FrameBuffer -->|"referenziert"| ImageViews["ImageViews"]
```

* **Klassen**:
    
    * `VulkanSwapchain`
        
    * `VulkanSwapchainManager`
        
    * `VulkanRenderPass`
* **Strukturen**:
    
    * `SwapchainBuildInfo` .-> *Reines Readonly-Konfigurationsobjekt.*
        
    * `VulkanFrameBuffer` .-> *Implementiert IDisposable zur Pufferverwaltung.*
        
* **Schnittstellen**:
    
    * `IDisposable` .-> *Schnittstelle zur Bereinigung verwalteter und unverwalteter Ressourcen.*
          

---
