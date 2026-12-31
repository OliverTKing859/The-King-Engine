---
Datum: 01.08.2026
Status: Legacy
Architektur: 4.x
Ersetzt durch: "[[Graphics Layer (WIP)]]"
Siehe auch:
  - "[[VulkanBackend]]"
  - "[[VulkanCommand]]"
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

# 🌋 Vulkan-Core Subsystem

Das Subsystem **Vulkan-Core** umfasst die Klassen `VulkanExtensions` und `VulkanInstance`. Es bildet die fundamentale Zugriffsebene auf die Vulkan-API innerhalb der TKingEngine und ist für die Bereitstellung, Konfiguration sowie den Lebenszyklus des nativen Vulkan-Instanz-Handles (`Instance`) und das zugehörige unmanaged Speicher-Marshalling verantwortlich.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespace**: 
    
    * `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCore.VkExtensions`
        
    * `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCore.VkInstance`
        

### ❓ Warum existiert diese Klasse?

* **VulkanInstance**: Existiert zur Kapselung des nativen Vulkan `Instance`-Handles. Sie verarbeitet Anwendungsmetadaten, aktiviert geforderte Instanz-Erweiterungen sowie Validierungslayer und verwaltet die Erstellung, den Besitz und die Freigabe des nativen Vulkan-Instance-Handles.
    
* **VulkanExtensions**: Existiert als Hilfsklasse, um die Konvertierung zwischen verwalteten .NET `string[]`-Arrays und unmanaged UTF-8-Zeiger-Arrays (`byte**`) durchzuführen, die von der nativen Vulkan-C-API vorausgesetzt werden.
    

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IDisposable` – *Implementiert durch `VulkanInstance` zur Freigabe des nativen Handles.*
        
* **Klasseneigenschaften**:
    
    * `VulkanExtensions`: `internal static class`
        
    * `VulkanInstance`: `internal sealed unsafe class`
        
    * `DeviceExtensions`: Stellt die Standardlisten für Instance- und Device-Extensions bereit.
        
* **Verwendungs-Beziehungen**:
    
    * `VulkanInstance` nutzt `VulkanExtensions` zur Konvertierung der Extension- und Layer-Namen.
        
    * `VulkanInstance` nutzt `VulkanValidationLayers.AreSupported()` und `VulkanValidationLayers.Enabled`.
        
    * `VulkanInstance` nutzt das Silk.NET API-Objekt `Vk`.
        
    * `VulkanExtensions` nutzt `SilkMarshal` für unmanaged Speicher-Allokationen und String-Konvertierungen.
        

### ❓ Warum wurde diese Architektur entschieden?

Die Trennung zwischen der Instanz-Verwaltung (`VulkanInstance`) und dem Konvertierungs-Utility (`VulkanExtensions`) wurde gewählt, um das Marshalling verwalteter Zeichenketten in unmanaged UTF-8-Zeiger von der Vulkan-Instanzerstellung zu entkoppeln.

* **Gründe für das Design:**
    
    * **Ressourcensicherheit:** Unmanaged Speicherallokationen für C-Strings werden in `VulkanExtensions` isoliert und über explizite Allokations-/Freigabemethoden gekapselt.
        
    * **Kapselung & RAII:** `VulkanInstance` stellt über das `IDisposable`-Muster sicher, dass das native Vulkan-Handle beim Zerstören der Instanz wieder freigegeben wird.
        

### ❓ Fehlerverhalten?

* In `VulkanExtensions.ToPointerArray` wird eine `ArgumentNullException` geworfen, falls das übergebene String-Array `null` ist.
    
* In `VulkanInstance.CreateInstance` wird eine `InvalidOperationException` geworfen, wenn der native API-Aufruf `vkApi.CreateInstance` ein Ergebnis ungleich `Result.Success` zurückgibt.
    
* Exceptions bei der Instanzerstellung werden an den Aufrufer weitergegeben; unmanaged temporäre Strings und Zeiger-Arrays werden im `finally`-Block dennoch zuverlässig freigegeben.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

1. `VulkanExtensions` allokiert Speicherplatz für ein Zeiger-Array (`byte**`) via `SilkMarshal.Allocate` und wandelt jeden verwalteten String mittels `SilkMarshal.StringToPtr` in einen UTF-8 `byte*` um. `FreePointerArray` gibt die einzelnen String-Zeiger sowie das äußere Array wieder frei.
    
2. `VulkanInstance` prüft bei der Instanziierung die Verfügbarkeit von Validation Layern via `VulkanValidationLayers.AreSupported()`. Sie konvertiert den Anwendungs- und Engine-Namen sowie die Extension- und Layer-Listen in temporären unmanaged Speicher. Das Ergebnis wird im `Handle`-Property gespeichert. Im `finally`-Block werden alle temporären unmanaged Pointer-Arrays freigegeben.
    

### ❓ Welche Prozesse führt sie aus?

1. **ToPointerArray:** Reserviert unmanaged Speicher und wandelt C#-Strings in UTF-8-C-Strings um.
    
2. **FreePointerArray:** Iteriert über unmanaged Zeiger-Arrays und gibt den reservierten Speicher frei.
    
3. **CreateInstance:** Konfiguriert Anwendungs- und Engine-Metadaten (`ApiVersion = Vk.Version13`), bindet Extensions (`VK_KHR_surface`, `VK_KHR_win32_surface`, `VK_EXT_debug_utils`) und Layer ein und erstellt das `Instance`-Handle.
    
4. **Dispose:** Zerstört das native Handle über `vkApi.DestroyInstance` und setzt den Zustand zurück.
    
* **Was darf sie nicht tätigen?**: Nicht für die Erzeugung von Devices, Swapchains oder Renderpasses zuständig.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: `VulkanExtensions` stellt Hilfsfunktionen für `VulkanInstance` (und potenzielle andere Vulkan-Klassen) bereit; `VulkanInstance` verwaltet das Instanz-Handle für das Grafiksubsystem der Engine.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Bereitstellung der Standardlisten für Vulkan-Instance- und Device-Extensions.
        
    * Sichere Konvertierung und Speicherbereinigung unmanaged UTF-8 String-Arrays.
        
    * Erstellung und Zerstörung des nativen `Instance`-Handles.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Ausführung von Zeichenbefehlen oder Pipeline-Verwaltung.
        
    * Direkte Implementierung des Logging-Frameworks.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `string[] extension- oder layer-Namen` in `VulkanExtensions.ToPointerArray()`.
        
    * `Vk vkApi` im Konstruktor von `VulkanInstance`.
        
* **Output**:
    
    * `byte**` (unmanaged Pointer-Array) aus `ToPointerArray()`.
        
    * `Instance Handle` als Property von `VulkanInstance`.
        
* **Datenfluss**: Managed Strings werden in unmanaged `byte**`-Zeiger strukturiert, an die native Vulkan-C-API (`CreateInstance`) übergeben und anschließend im unmanaged Speicher wieder freigegeben.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Unmanaged Memory Allocation**: Speicherallokationen finden synchron während der Aufrufe statt.
    
* `VulkanInstance` ist intern synchronisiert bzgl. Initialisierung. Nicht explizit thread-sicher für parallele Multi-Thread-Zugriffe ohne externe Synchronisation.
    

### ❓ Hat es besondere Performance Regeln?

* Allokationen von unmanaged Speicher finden temporär während `CreateInstance` statt und werden im `finally`-Block sofort wieder bereinigt, um Speicherlecks zu vermeiden.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Gültiges `Vk`-API-Objekt von Silk.NET muss beim Aufruf des Konstruktors von `VulkanInstance` bereitgestellt werden.
    
* Das Vulkan-Laufzeitsystem und die angeforderten Instance-Extensions müssen auf dem Zielsystem verfügbar sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Gibt alle allokierten UTF-8-String-Zeiger sowie das zugehörige Pointer-Array frei.
    
* **Invariante**: Nach Aufruf von `Dispose()` auf `VulkanInstance` ist das `Handle` auf `default` gesetzt und `isDisposed` ist `true`. Mehrfache `Dispose()`-Aufrufe sind wirkungslos.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

* `VulkanInstance` durchläuft folgende Lifecycle-Phasen:
    
    1. `Initialization` (Konstruktor-Aufruf & `CreateInstance`)
        
    2. `Runtime` (Bereitstellung des `Handle`)
        
    3. `Dispose` (`Dispose`-Aufruf & `DestroyInstance`)
        

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie stellt in der Initialisierungsphase den Einstiegspunkt zur Vulkan-API bereit und gibt diesen in der Teardown-Phase wieder frei.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird die Klasse nicht initialisiert, existiert kein Vulkan-Instanz-Handle und somit kein Zugriff auf Grafikressourcen. Wird `Dispose` nicht aufgerufen, bleibt das native Vulkan-Instanz-Handle bis zum Prozessende unbereinigt.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Das Diagramm beschreibt den unmanaged Konvertierungs- und Bereinigungsfluss während der Instanzerstellung:

```

[Managed string[]] ➔ VulkanExtensions.ToPointerArray() ➔ [Unmanaged byte**] ➔ vkApi.CreateInstance() ➔ VulkanExtensions.FreePointerArray()

```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    VulkanInstance .-> IDisposable
    
    VulkanInstance -->|verwendet| VulkanExtensions
    VulkanInstance -->|nutzt| VulkanValidationLayers
    VulkanInstance -->|interagiert mit| Silk_Vk[Silk.NET.Vulkan.Vk]
    
    VulkanExtensions -->|allokiert/freigibt Speicher via| SilkMarshal[Silk.NET.Core.Native.SilkMarshal]
    
    VulkanInstance -->|erzeugt und besitzt| NativeInstance[Silk.NET.Vulkan.Instance]
```

* **Interfaces**:
    
    * `IDisposable`
        
* **Klassen & Structs**:
    
    * `VulkanExtensions`
        
    * `VulkanValidationLayers`
        
    * `Silk.NET.Vulkan.Vk`
        
    * `Silk.NET.Vulkan.Instance`
        
    * `Silk.NET.Core.Native.SilkMarshal`
        

---
