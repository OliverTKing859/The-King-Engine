---
Datum: 01.08.2026
Status: Legacy
Architektur: 4.x
Ersetzt durch: "[[Graphics Layer (WIP)]]"
Siehe auch:
  - "[[VulkanBackend]]"
  - "[[VulkanCommand]]"
  - "[[VulkanCore]]"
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

# 🌋 Vulkan-Device-Layer

Dieses Dokument beschreibt die Klassen `VulkanPhysicalLogicalDevice` und `VulkanDeviceContext`, welche den physischen und logischen Initialisierungs- sowie Kontext-Layer der Vulkan-Grafik-Pipeline innerhalb der TKingEngine bilden.

---

# 🧠 VulkanPhysicalLogicalDevice

Die Klasse `VulkanPhysicalLogicalDevice` ist verantwortlich für die Enumeration des physischen Grafikadapters (GPU), die Bestimmung der geeigneten Queue-Familien sowie die Erstellung und Verwaltung des logischen Vulkan-Devices und seiner Ausführungs-Queues.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespace**: 
    
    * **Implementierung**: `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDevice.VkPhysicalLogicalDevice`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als Hardware-Adapter und Device-Controller. Sie übernimmt die Auswahl einer geeigneten GPU, ermittelt kompatible Graphics- und Present-Queue-Familien und erstellt daraus das logische Vulkan-Device einschließlich der benötigten Queue-Handles.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `System.IDisposable` – *Schnittstelle zur geordneten Freigabe der nativen Vulkan-Device-Ressourcen.*
        

* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `unsafe` (Verwendet Zeigeroperationen für interop mit Silk.NET/Vulkan Native APIs).
        

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur kombiniert die Selektion des physischen Geräts mit der Erstellung des logischen Geräts in einem dedizierten Steuerungsobjekt.

**Gründe für das Design:**

* **Deterministische Initialisierungs-Pipeline:** Die Reihenfolge von Enumeration, Queue-Familien-Auswahl und Logical-Device-Erzeugung ist strikt gekapselt.
    
* **Prozess-Kapselung:** Reduziert die Komplexität externer Aufrufer, indem die Prüf- und Erstellungsschritte intern abgewickelt werden.
    

### ❓ Fehlerverhalten?

* **Exception-Typ:** `System.InvalidOperationException`
    
* **Fehlerursachen:**
    
    * Keine Vulkan-fähige GPU auf dem System gefunden (`deviceCount == 0`).
        
    * Instanz-Erweiterung `VK_KHR_surface` nicht verfügbar (`TryGetInstanceExtension` schlägt fehl).
        
    * Keine GPU gefunden, die sowohl Graphics- als auch Presentation-Queue-Familien unterstützt.
        
    * Die native Erstellung des logischen Devices schlägt fehl (`vkApi.CreateDevice` liefert nicht `Result.Success`).
        
* **Fehlerbehandlung:** Fehler werden über die `logger`-Instanz protokolliert und anschließend als `InvalidOperationException` an den Aufrufer weitergereicht.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Beim Aufruf des Konstruktors wird über `SelectPhysicalDevice` die Hardware auf passende Queue-Familien untersucht. Sobald eine geeignete GPU identifiziert ist, erstellt `CreateLogicalDevice` die native `Device`-Instanz unter Berücksichtigung eindeutiger Queue-Familien-Indizes und holt die Handles für `GraphicsQueue` und `PresentQueue` ein.

### ❓ Welche Prozesse führt sie aus?

1. **Physical Device Selection (`SelectPhysicalDevice`):**
    
    * Fragt die Anzahl verfügbarer GPUs ab.
        
    * Prüft die Verfügbarkeit der `KhrSurface`-Erweiterung.
        
    * Iteriert über physische Geräte und prüft diese via `TryFindQueueFamilies`.
        
2. **Queue Family Resolution (`TryFindQueueFamilies`):**
    
    * Durchsucht Queue-Eigenschaften der GPU nach `QueueFlags.GraphicsBit`.
        
    * Prüft via `GetPhysicalDeviceSurfaceSupport`, ob die Queue Präsentation auf der Oberfläche unterstützt.
        
3. **Logical Device Creation (`CreateLogicalDevice`):**
    
    * Ermittelt eindeutige Queue-Indizes (falls Graphics- und Present-Queue identisch sind).
        
    * Erstellt `DeviceQueueCreateInfo` Strukturen mit Priorität 1.0f.
        
    * Aktiviert erforderliche Device-Extensions via `VulkanExtensions`.
        
    * Ruf `vkApi.CreateDevice` auf und ruft anschließend die Queues über `vkApi.GetDeviceQueue` ab.
        
    * Anschließend werden die Graphics- und Present-Queues über `vkApi.GetDeviceQueue()` aus dem logischen Device abgerufen.
        
4. **Wait Idle (`WaitIdle`):**
    
    * Blockiert die Ausführung über `vkApi.DeviceWaitIdle`, bis alle Befehle auf dem Device abgeschlossen sind.
        
5. **Disposal (`Dispose`):**
    
    * Zerstört das logische Device über `vkApi.DestroyDevice` und setzt alle lokalen Handles auf `default`.
        
* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Führt Hardware-Selektion und Kontext-Erstellung für das Grafik-Subsystem aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Enumeration und Auswahl einer passenden physischen GPU.
        
    * Auflösung der Queue-Familien-Indizes für Rendering und Präsentation.
        
    * Erzeugung des logischen `Device`-Handles.
        
    * Aktivierung der für den Renderer benötigten Vulkan Device Extensions.
        
    * Bereitstellung der Ausführungs-Queues (`GraphicsQueue`, `PresentQueue`).
        
    * Freigabe des logischen Devices beim Beenden.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Erzeugung der Vulkan-Instanz oder des `SurfaceKHR` (werden von außen übergeben).
        
    * Verwaltung von Swapchain, Renderpasses oder Pipeline-States.
        
    * Auswahl oder Aktivierung optionaler Vulkan Features.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `Vk vkApi` (API Entry Point)
        
    * `Instance vkInstance` (Native Vulkan-Instanz)
        
    * `SurfaceKHR surfaceKHR` (Ziel-Display-Oberfläche)
        
* **Output**:
    
    * `PhysicalDevice` (Eigenschaften & Handhabung der ausgewählten GPU)
        
    * `Device LogicalDevice` (Aktiver logischer Kontext)
        
    * `uint GraphicsFamily`, `uint PresentFamily` (Indizes der Queue-Familien)
        
    * `Queue GraphicsQueue`, `Queue PresentQueue` (Handles für Befehlsübermittlung)
        
* **Datenfluss**: Parameter fließen in den Konstruktor ein -> Selektion ermittelt Indizes und Handles -> Freigabe der Properties für nachfolgende Rendering-Prozesse.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Nicht Thread-safe. Zugriffe auf Aufrufe wie `Dispose` oder Setup-Methoden erfolgen sequentiell im Initialisierungs- / Teardown-Thread.
    

### ❓ Hat es besondere Performance Regeln?

* Allokationen und unmanaged Speicherreservierungen (Pointers/Fixed Blocks) beschränken sich auf die Initialisierungsphase.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Gültige und initialisierte Instanzen von `Vk`, `Instance`, `SurfaceKHR` sowie ein funktionsfähiger `ILogger`.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Nach erfolgreicher Instanziierung sind `PhysicalDevice`, `LogicalDevice`, `GraphicsQueue` und `PresentQueue` gültig und einsatzbereit.
    
* **Invariante**: Nach dem Aufruf von `Dispose` sind die Handles zurückgesetzt (`default`) und `isDisposed` ist `true`.
    

---

## 🩷 Cycle

Nicht relevant. Die Klasse implementiert keine der Orchestrator- oder Lifecycle-Phasen der Engine.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das folgende Diagramm beschreibt den internen Ablauf der Initialisierung innerhalb der Klasse:

```mermaid
graph TD
    A[Konstruktor Aufruf] --> B[SelectPhysicalDevice]
    B --> C{GPU vorhanden?}
    C -- Nein --> D[Throw InvalidOperationException]
    C -- Ja --> E[TryFindQueueFamilies]
    E --> F{Graphics & Present Support?}
    F -- Nein --> D
    F -- Ja --> G[CreateLogicalDevice]
    G --> H{CreateDevice Success?}
    H -- Nein --> D
    H -- Ja --> I[GetDeviceQueue Handles]
    I --> J[Bereit für Betrieb]
````

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
graph TD
    VkDeviceContext[VulkanDeviceContext] .->|stellt bereit| VkApi[Vk API]
    VkDeviceContext .->|stellt bereit| VkInstance[Instance]
    
    VkApi -->|Input| PhysicalLogicalDevice[VulkanPhysicalLogicalDevice]
    VkInstance -->|Input| PhysicalLogicalDevice
    Surface[SurfaceKHR] -->|Input| PhysicalLogicalDevice
    
    PhysicalLogicalDevice -->|erzeugt| LogicalDevice[Device]
    PhysicalLogicalDevice -->|extrahiert| GraphicsQueue[Graphics Queue]
    PhysicalLogicalDevice -->|extrahiert| PresentQueue[Present Queue]
```

* **System / Interfaces**:
    
    * `System.IDisposable`
        
* **Klassen / Typen**:
    
    * `Silk.NET.Vulkan.Vk`
        
    * `Silk.NET.Vulkan.Instance`
        
    * `Silk.NET.Vulkan.PhysicalDevice`
        
    * `Silk.NET.Vulkan.Device`
        
    * `Silk.NET.Vulkan.SurfaceKHR`
        
    * `Silk.NET.Vulkan.Queue`
        
    * `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCore.VkExtensions.VulkanExtensions`
        

---

# 🌋 Vulkan-Device-Context

Die Klasse `VulkanDeviceContext` dient als zentraler Bootstrap-Kontext für den Vulkan-Backend-Layer und verwaltet die grundlegenden Instanz- und Diagnose-Objekte.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespace**:
    
    * **Implementierung**: `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDevice.VkDeviceContext`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als primärer Einstiegspunkt (Instance-Level Bootstrap Layer), um die Silk.NET API-Bindings (`Vk`), die globale Vulkan-Instanz (`VulkanInstance`) sowie den Debug-Messenger (`VulkanDebugMessenger`) in einer gemeinsamen Lebensdauereinheit zusammenzufassen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `System.IDisposable` – _Schnittstelle zur Kaskadierten Entsorgung der verwalteten Core-Objekte._
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        

### ❓ Warum wurde diese Architektur entschieden?

Kapselung aller instanzweiten Vulkan-Komponenten in einem einzigen Wurzel-Kontext zur vereinfachten Übergabe und sauberen Ressourcen-Freigabe.

**Gründe für das Design:**

* **Zentrale Kapselung:** Verhindert das lose Verwalten von API-Handles und stellt sicher, dass Debugging und Instanz synchron initialisiert werden.
    

### ❓ Fehlerverhalten?

Fehler bei der Initialisierung von `Vk.GetApi()`, `VulkanInstance` oder `VulkanDebugMessenger` werden direkt aus deren jeweiligen Konstruktoren nach oben durchgereicht.

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Bei der Instanziierung fordert die Klasse über `Vk.GetApi()` die nativen Funktionszeiger an, baut die `VulkanInstance` auf und registriert darauf aufbauend den `VulkanDebugMessenger` für das Auffangen von Validierungs-Meldungen.

### ❓ Welche Prozesse führt sie aus?

1. **Initialization:**
    
    * Holt die API-Einstiegspunkte via `Vk.GetApi()`.
        
    * Instanziiert `VulkanInstance`.
        
    * Erstellt den `VulkanDebugMessenger` gebunden an die `Instance.Handle`.
        
2. **Teardown (`Dispose`):**
    
    * Ruft in umgekehrter Reihenfolge `Dispose()` auf `DebugMessenger`, `Instance` und `Api` auf.
        

* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Dient als Container und Lifecycle-Hülle für die übergeordneten Vulkan-Instanz-Objekte.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Abrufen und Bereitstellen des zentralen `Vk`-API-Objekts.
        
    * Erzeugung und Lebensdauerverwaltung der `VulkanInstance`.
        
    * Erzeugung und Lebensdauerverwaltung des `VulkanDebugMessenger`.
        
    * Verwaltung der Lebensdauer der globalen Vulkan-Instanzobjekte.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Selektion physischer GPUs oder Erzeugung logischer Devices (Aufgabe von `VulkanPhysicalLogicalDevice`).
        
    * Erstellung von Render-Oberflächen oder Pipelines.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `ILogger logger` (im Konstruktor zur Diagnose-Protokollierung)
        
* **Output**:
    
    * `Vk Api`
        
    * `VulkanInstance Instance`
        
    * `VulkanDebugMessenger DebugMessenger`
        
* **Datenfluss**: Logger geht ein -> Objekte werden hierarchisch konstruiert -> Properties stehen dem System zur Verfügung.
    

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Nicht Thread-safe.
    

### ❓ Hat es besondere Performance Regeln?

* Einmalige Initialisierung beim Engine- / Grafik-Start.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Gültige Vulkan-Laufzeitumgebung auf dem Zielsystem für `Vk.GetApi()`.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Solange der Kontext aktiv ist, stehen ein gültiges `Api`-Binding, eine `Instance` und ein aktiver `DebugMessenger` zur Verfügung.
    
* **Garantie**: Nach erfolgreicher Konstruktion sind `Api`, `Instance` und `DebugMessenger` vollständig initialisiert und bleiben bis zum Aufruf von `Dispose()` gültig.
    

## 🩷 Cycle

Nicht relevant.

## 🐍 Pipeline

Nicht relevant.

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
graph TD
    DeviceContext[VulkanDeviceContext] ==>|erzeugt & besitzt| VkApi[Vk.GetApi]
    DeviceContext ==>|erzeugt & besitzt| Instance[VulkanInstance]
    DeviceContext ==>|erzeugt & besitzt| DebugMessenger[VulkanDebugMessenger]
    
    Instance -->|Handle Input| DebugMessenger
```

* **System / Interfaces**:
    
    * `System.IDisposable`
        
* **Klassen / Typen**:
    
    * `Silk.NET.Vulkan.Vk`
        
    * `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCore.VkInstance.VulkanInstance`
        
    * `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDiagnostics.VkDebugMessenger.VulkanDebugMessenger`
        

---
