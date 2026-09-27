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
> Diese Seite verwendet die entfernten Infrastructure-Pfade und ist nur eine historische Referenz. Der aktive Triangle-Pfad laedt Embedded-SPIR-V direkt in `VulkanContext`; siehe [[Graphics Layer (WIP)]].

# 🧱 VulkanShaderModule

Die Klasse `VulkanShaderModule` kapselt den Ladevorgang einer kompilierten SPIR-V-Shaderdatei von der Festplatte und verwaltet die Erstellung sowie die Lebensdauer eines nativen Vulkan `ShaderModule`-Handles auf dem logischen GPU-Device.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespace**: 
    
    * **Schnittstelle**: `System.IDisposable`
        
    * **Implementierung**: `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkShader.VkShaderModule`
        

### ❓ Warum existiert diese Klasse?

Die Klasse verwaltet die Erstellung und Lebensdauer eines nativen Vulkan ShaderModule Handles.

Sie akzeptiert vorkompilierte SPIR-V-Binärdaten als Eingabe und überführt diese über die Vulkan API in ein GPU-verwendbares ShaderModule.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IDisposable` – *Schnittstelle für das deterministische Aufräumen von nativen/unmanaged Vulkan-Ressourcen.*
        
* **Klasseneigenschaften**:
    
    * `internal` (Nur innerhalb des eigenen Assemblies sichtbar).
        
    * `sealed` (Kann nicht vererbt werden).
        
    * `unsafe` (Verwendet Zeigeroperationen für Vulkan-Interoperabilität).
        
* **Abhängigkeiten / Interaktionen**:
    
    * `Silk.NET.Vulkan.Vk` – *API-Funktionseinstiegspunkt zur Interaktion mit Vulkan.*
        
    * `Silk.NET.Vulkan.Device` – *Logisches Vulkan-Geräte-Handle zur Erstellung und Zerstörung des Shader-Moduls.*
        
    * `Silk.NET.Vulkan.ShaderModule` – *Natives Vulkan-Handle für den erzeugten Shader.*
        
    * Die aktuelle Implementierung lädt SPIR-V-Daten direkt aus dem Dateisystem. Langfristig sollte der Datei-Zugriff durch eine separate Shader-Resource- oder Cache-Schicht abstrahiert werden.
        

### ❓ Warum wurde diese Architektur entschieden?

Die Trennung zwischen externer Shader-Kompilierung und internem Modul-Laden wurde gewählt, um die Laufzeit-Engine schlank zu halten.

* **Gründe für das Design:**
    
    * **Kapselung von Native-Calls:** Der Umgang mit `fixed`-Pointern, `ShaderModuleCreateInfo` und unmanaged API-Aufrufen wird vollständig vor höheren Layern isoliert.
        
    * **Ressourcensicherheit:** Die Implementierung von `IDisposable` garantiert die geordnete Zerstörung des nativen `ShaderModule`-Handles.
        
    * **Keine In-Engine-Kompilierung:** Es wird bewusst vorausgesetzt, dass SPIR-V-Dateien vorkompiliert vorliegen, um Laufzeit-Overhead durch Shader-Compilations zu vermeiden.
        

### ❓ Fehlerverhalten?

* **Was passiert genau bei Exception Fehlern?**:
    
    * Wenn die angegebene Shader-Datei unter `shaderPath` nicht existiert, wird eine `FileNotFoundException` ausgelöst.
        
    * Wenn der native Vulkan-API-Aufruf `vkApi.CreateShaderModule` ein anderes Ergebnis als `Result.Success` zurückgibt, wird eine `InvalidOperationException` geworfen.
        
* **Werden Fehler behandelt oder weitergegeben?**:
    
    * Fehler werden intern mit dem Logger protokolliert (`logger.Error`) und anschließend als Exceptions an den Aufrufer weitergegeben.
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die Klasse wird über den Konstruktor unter Angabe des API-Handles, des logischen Devices, des Dateipfads und des Loggers instanziiert. Beim Erzeugen werden die benötigten SPIR-V-Daten bereitgestellt.
Die Klasse erstellt daraus über vkCreateShaderModule ein natives Vulkan ShaderModule Handle.

Die ShaderStage-Zuordnung erfolgt erst später während der Pipeline-Erstellung. Bei Aufruf von `Dispose()` wird das Handle über `vkApi.DestroyShaderModule` wieder freigegeben.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion & Initialisierung:** Speichert die übergebenen Abhängigkeiten (`vkApi`, `vkDevice`, `logger`) und führt die interne Methode `Create(shaderPath)` aus.
    
2. **SPIR-V Bereitstellung:** Lädt aktuell die Binärdaten über File.ReadAllBytes. Dieser Schritt könnte zukünftig durch einen Shader-Cache ersetzt werden.
    
3. **Native Modulerstellung:** Heftet den Speicherbereich der Bytes fest, konfiguriert `ShaderModuleCreateInfo` mit Typ, Dateigröße sowie Zeiger auf den Code und erzeugt das `ShaderModule`.
    
4. **Disposal / Destruktion:** Prüft bei `Dispose()`, ob das Modul bereits entsorgt wurde (`isDisposed`). Falls nicht und falls ein gültiges Handle (`Handle.Handle != 0`) vorliegt, wird `DestroyShaderModule` aufgerufen und das Handle zurückgesetzt.
    
* **Was darf sie nicht tätigen?**: Sie führt keine Laufzeit-Kompilierung von High-Level-Shadern (z. B. HLSL/GLSL zu SPIR-V) durch.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie erfüllt die Aufgabe der Ressourcenverwaltung eines spezifischen Vulkan-Shader-Moduls für das übergeordnete Grafiksicherungs-System.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Das Laden von vorkompilierten SPIR-V-Binärdateien vom Dateisystem.
        
    * Das Erzeugen des nativen Vulkan `ShaderModule`-Handles auf dem angegebenen `Device`.
        
    * Die Lebensdauerverwaltung und sichere Freigabe des nativen Handles.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Das Kompilieren von Quellcode in SPIR-V-Binärdaten.
        
    * Die Zuweisung des Shaders zu einer Pipeline-Stage (z. B. Pipeline-Creation).
        
    * Shader-Reflection, Hot-Reloading oder Caching (als zukünftige Erweiterungen im Quellcode vermerkt).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `Vk vkApi` (Vulkan API Function Pointer container)
        
    * `Device vkDevice` (Logisches Vulkan Device)
        
    * `string shaderPath` (Dateipfad zur SPIR-V-Binärdatei)
        
* **Output**:
    
    * `ShaderModule Handle` (Natives Vulkan Handle über die Property `Handle`)
        
* **Datenfluss**: Der Dateipfad geht in die Methode ein -> die SPIR-V-Datei wird als `byte[]` gelesen -> der Zeiger darauf geht in die Vulkan API `CreateShaderModule` -> das native `ShaderModule`-Handle wird in der Eigenschaft `Handle` gespeichert.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Während der Initialisierung entstehen temporäre CPU-Speicherallokationen für die SPIR-V-Binärdaten. Nach erfolgreicher Erstellung verbleibt nur das native Vulkan ShaderModule Handle.
    

### ❓ Hat es besondere Performance Regeln?

* Allokationen von Speicher (Einlesen der Bytes via `File.ReadAllBytes`) und native GPU-Ressourcenerstellungen finden ausschließlich im Konstruktor statt. Die Eigenschaft `Handle` bietet direkten Zugriff ohne weitere Allokationen.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Auf dem Dateisystem muss unter dem übergebenen Pfad `shaderPath` eine gültige, vorkompilierte SPIR-V-Datei vorhanden sein.
    
* Das übergebene `Device` und die `Vk`-Instanz müssen gültig und initialisiert sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Nach erfolgreicher Konstruktion besitzt die Klasse ein gültiges Vulkan ShaderModule Handle. Die Gültigkeit besteht bis Dispose() aufgerufen wird.
    
* **Invariante**: Die `Dispose()`-Methode ist idempotent; ein mehrfaches Aufrufen führt zu keinen redundanten Nativ-Zerstörungsaufrufen auf dem Vulkan-Gerät.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Nicht relevant. Die Klasse implementiert weder die Orchestrator-Phasen noch die Engine-Lifecycle-Phasen. Sie folgt lediglich dem `IDisposable`-Lebenszyklus (Erstellung via Konstruktor -> Nutzung -> Zerstörung via `Dispose()`).

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den sequentiellen Daten- und Erstellungsfluss innerhalb der Klasse von der Datei bis zum nativen Vulkan-Handle.

```mermaid
graph TD

Input[SPIR-V Binary Data] --> Create[vkCreateShaderModule]

Create --> Handle[Vulkan ShaderModule]

Handle --> Dispose[vkDestroyShaderModule]

```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Consumer[Graphics Infrastructure] -->|instanziiert mit Pfad| VulkanShaderModule
    VulkanShaderModule .->|implementiert| IDisposable
    VulkanShaderModule -->|nutzt| VkAPI[Silk.NET.Vulkan.Vk]
    VulkanShaderModule -->|verwendet| VkDevice[Silk.NET.Vulkan.Device]
    VulkanShaderModule -->|erzeugt & hält| VkHandle[Silk.NET.Vulkan.ShaderModule]

```

* **Interfaces**:
    
    * `System.IDisposable`
        
* **Systeme / API**:
    
    * `Silk.NET.Vulkan.Vk`
        
    * `Silk.NET.Vulkan.Device`
        
    * `Silk.NET.Vulkan.ShaderModule`
        

---
