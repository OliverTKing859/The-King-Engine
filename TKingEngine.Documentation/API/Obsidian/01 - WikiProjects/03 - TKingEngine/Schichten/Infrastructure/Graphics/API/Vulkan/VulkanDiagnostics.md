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

# 🌋 Vulkan-Diagnose & Validation Layer Subsystem

Dokumentation der Klassen `VulkanValidationLayers` und `VulkanDebugMessenger` innerhalb des Vulkan-Diagnose-Subsystems der TKingEngine.

---

# 🛠️ VulkanValidationLayers

Utility-Klasse zur Überprüfung und Validierung der auf dem Zielsystem verfügbaren Vulkan Validation Layers.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespace**: 
    
    * **Implementierung**: `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDiagnostics.VkValidation`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als statische Helper-Utility, um vor der Instanziierung der Vulkan-Instance sicherzustellen, dass die für die Diagnose benötigten Validation Layers (insbesondere `VK_LAYER_KHRONOS_validation`) vom Treiber/System unterstützt werden.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * Keine Verträge oder Interfaces.
        
* **Verwendete Typen**:
    
    * `Silk.NET.Vulkan.Vk` – *Vulkan API-Einstiegspunkt für Systemabfragen.*
        
    * `Silk.NET.Vulkan.LayerProperties` – *Native Vulkan-Struktur zur Repräsentation von Layer-Eigenschaften.*
        
* **Klasseneigenschaften**:
    
    * `internal static class` (Kann nicht instanziiert oder vererbt werden).
        

### ❓ Warum wurde diese Architektur entschieden?

Es wurde eine zustandslose, statische Utility-Klasse gewählt, da es sich um eine reine Hilfsfunktion ohne dauerhafte Laufzeit-Zustände handelt, die isoliert während der Initialisierungsphase aufgerufen werden kann.

### ❓ Fehlerverhalten?

* Gibt ein erforderlicher Validation Layer nicht in der Vulkan-Laufzeitumgebung zurück, liefert die Methode `false`.
    
* Der Rückgabewert der nativen Vulkan-Funktion `EnumerateInstanceLayerProperties` wird derzeit nicht explizit ausgewertet.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die Klasse hält ein Array geforderter Layer-Namen (`Enabled`). Die Methode `AreSupported` ruft mittels zwei unseinen (unsafe) Aufrufen von `EnumerateInstanceLayerProperties` erst die Anzahl und danach die detaillierten Eigenschaften der auf dem System vorhandenen Layers ab. Anschließend gleicht sie die geforderten Layer-Namen mit den verfügbaren Layer-Namen ab.

### ❓ Welche Prozesse führt sie aus?

1. **Layer-Count ermitteln**: Ruft `api.EnumerateInstanceLayerProperties(&layerCount, null)` auf, um die Anzahl verfügbarer Layers zu bestimmen.
    
2. **Layer-Daten abrufen**: Allokiert ein verwaltetes `LayerProperties[]`-Array und füllt es über `api.EnumerateInstanceLayerProperties(&layerCount, availablePtr)`.
    
3. **String-Matching**: Konvertiert die nativen C-Strings (`LayerName`) mittels `SilkMarshal.PtrToString` und vergleicht sie mit den Einträgen aus `Enabled`.
    
4. **Ergebnis-Rückgabe**: Liefert `true`, wenn alle Einträge aus `Enabled` gefunden wurden, andernfalls `false`.
    
* **Was darf sie nicht tätigen?**: Sie darf keine eigenen Vulkan-Instanzen erstellen, keine Log-Meldungen ausgeben und keine Zustände speichern.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt eine reine Prüfaufgabe für das übergeordnete Grafikinfrastruktur- / Initialisierungssystem aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Bereitstellung der durch die Engine definierten Validation Layer-Konfiguration.
        
    * Validierung der Layer-Verfügbarkeit auf der Vulkan-Laufzeitumgebung.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Aktivierung oder Bindung der Layers in der Vulkan-Instance.
        
    * Generierung oder Verarbeitung von Validierungs- oder Logging-Meldungen.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `Vk api` (Vulkan API Entry Point) über die Methode `AreSupported(Vk api)`.
        
* **Output**:
    
    * `bool` (`true` wenn alle erforderlichen Layers verfügbar sind, sonst `false`).
        
* **Datenfluss**: Der API-Einstiegspunkt fließt rein, fragt native Treiberinformationen ab und gibt das Ergebnis als booleschen Wert zurück.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Statisch und zustandslos. Solange die übergebene `Vk`-Instanz thread-sicher aufgerufen werden kann, ist die Methode thread-sicher.
    

### ❓ Hat es besondere Performance Regeln?

* Allokiert während der Ausführung kurzzeitig ein Array (`LayerProperties[]`) im Heap sowie verwaltete Strings zur Laufzeit der Überprüfung.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Eine gültige Instanz von `Vk` muss vorhanden sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Liefert genau dann `true`, wenn ausnahmslos jeder in `Enabled` definierte Layer vom System gemeldet wird.
    

---

## 🩷 Cycle

Nicht relevant.

---

## 🐍 Pipeline

Nicht relevant.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    App[Graphics Initialization] .->|Ruft auf| VulkanValidationLayers[VulkanValidationLayers]
    VulkanValidationLayers .->|Nutzt für Abfrage| VkAPI[Silk.NET.Vulkan.Vk]
    VkAPI .->|Liest| LayerProperties[LayerProperties]
```

---

# ⚠️ VulkanDebugMessenger

Manager-Klasse zur Kapselung nativer Vulkan Debug Messenger Handles und Callback-Bindungen über die `VK_EXT_debug_utils`-Erweiterung.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Infrastructure`
    
* **Namespace**:
    
    * **Implementierung**: `TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDiagnostics.VkDebugMessenger`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um allgemeine Diagnosemeldungen, Validierungsfehler sowie Performance-Warnungen der Vulkan-Laufzeitumgebung entgegenzunehmen und an das Logging-System der Engine weiterzuleiten.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `System.IDisposable` – _Schnittstelle für die geordnete Freigabe nativer Handles und Erweiterungen._
        
* **Verwendete Typen**:
    
    * `Silk.NET.Vulkan.Vk` – _Vulkan API-Einstiegspunkt._
        
    * `Silk.NET.Vulkan.Instance` – _Vulkan Instance-Handle._
        
    * `Silk.NET.Vulkan.Extensions.EXT.ExtDebugUtils` – _Erweiterungs-Wrapper für VK_EXT_debug_utils._
        
    * `Silk.NET.Vulkan.DebugUtilsMessengerEXT` – _Nativer Handle des Messengers._
        
    * `Silk.NET.Vulkan.DebugUtilsMessengerCallbackFunctionEXT` – _Delegat-Typ für den nativen Callback._
        
* **Klasseneigenschaften**:
    
    * `internal sealed unsafe class` (Kann nicht vererbt werden, nutzt unmanaged Zeiger).
        

### ❓ Warum wurde diese Architektur entschieden?

Die Bindung als eigenständige, geordnete `IDisposable`-Instanz kapselt den kompletten Lebenszyklus des nativen Callbacks. Der Callback-Delegat wird als Feld referenziert, um zu verhindern, dass die Garbage Collection den unmanaged Funktionszeiger abräumt, während Vulkan noch Ereignisse sendet.

### ❓ Fehlerverhalten?

* Wenn die `VK_EXT_debug_utils`-Erweiterung auf der Vulkan-Instanz nicht verfügbar ist, wirft der Konstruktor eine `InvalidOperationException`.
    
* Wenn das Erstellen des Messengers via `CreateDebugUtilsMessenger` schlägt (Result != `Result.Success`), wird ebenfalls eine `InvalidOperationException` geworfen.
    
* In beiden Fehlerfällen erfolgt vor dem Werfen der Exception ein Eintrag im `logger`.
    

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Bei der Instanziierung prüft die Klasse das Vorhandensein der `VK_EXT_debug_utils`-Erweiterung, konfiguriert die gewünschten Message-Schweregrade (Info, Warning, Error) sowie Message-Typen (General, Validation, Performance) und registriert den privaten Callback `DebugCallback`. Auftretende Vulkan-Meldungen werden im Callback ausgewertet, in Textform umgewandelt und dem `logger` übergeben.

### ❓ Welche Prozesse führt sie aus?

1. **Extension Lookup**: Prüft und lädt `ExtDebugUtils` über `vkApi.TryGetInstanceExtension`.
    
2. **Callback Pinning**: Speichert die Methode `DebugCallback` im Feld `callbackDelegate`.
    
3. **Messenger Creation**: Konfiguriert `DebugUtilsMessengerCreateInfoEXT` und ruft `CreateDebugUtilsMessenger` auf.
    
4. **Diagnostic Handling (`DebugCallback`)**:
    
    * Extrahiert die Nachricht via `SilkMarshal.PtrToString`.
        
    * Ermittelt aus den MessageType-Flags die zutreffenden Diagnosekategorien und bildet daraus den Logging-Kontext.
        
    * Leitet die Nachricht entsprechend ihrer `DebugUtilsMessageSeverityFlagsEXT` an `logger.Error`, `logger.Warn` oder `logger.Info` weiter.
        
5. **Teardown (`Dispose`)**: Zerstört den nativen Messenger via `DestroyDebugUtilsMessenger` und gibt die Extension-Ressourcen frei.
    

* **Was darf sie nicht tätigen?**: Sie darf Ausführungspfade nicht blockieren und liefert im Callback stets `Vk.False` an Vulkan zurück.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie verarbeitet Diagnoseereignisse der Vulkan-Laufzeitumgebung stellvertretend für die Engine.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Registrierung und Lebenszyklusverwaltung des nativen Vulkan Debug Messengers.
        
    * Aufrechterhaltung der Referenz auf den Funktionsdelegaten zur Vermeidung von GC-Garbage-Collection.
        
    * Übersetzung nativer Vulkan-Diagnosemeldungen in das Format der Engine-Logs.
        
    * Sichere Freigabe der nativen Handles bei `Dispose`.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die Formatierung oder Ausgabe von Logs auf Konsole/Datei (obliegt der `ILogger`-Implementierung).
        
    * Die Behebung der in den Validierungsmeldungen beschriebenen Vulkan-Fehler.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `Vk vkApi`, `Instance vkInstance` über den Konstruktor.
        
    * Native Callback-Parameter (`DebugUtilsMessageSeverityFlagsEXT`, `DebugUtilsMessageTypeFlagsEXT`, `DebugUtilsMessengerCallbackDataEXT*`) bei Treiber-Events.
        
* **Output**:
    
    * Log-Aufrufe an das übergebene `ILogger`-Objekt.
        
    * Rückgabewert `uint` (`Vk.False`) im `DebugCallback`.
        
* **Datenfluss**: Vulkan-Treiber-Events fließen als unmanaged Zeiger in den `DebugCallback` ein, werden in Strings umgewandelt und an `ILogger` weitergereicht.
    

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* Nicht thread-sicher bezüglich Modifikation/Disposal. Der `DebugCallback` kann von Vulkan aus externen/mehreren Treibern-Threads aufgerufen werden und gibt Log-Nachrichten an `ILogger` weiter.
    

### ❓ Hat es besondere Performance Regeln?

* Pro Callback werden native Strings in verwaltete Strings konvertiert sowie eine temporäre `List<string>` und der zusammengesetzte Kategorien-String erzeugt. Da der Messenger ausschließlich für Diagnosezwecke vorgesehen ist, ist dieser Overhead im Debug-Betrieb unkritisch.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Die übergebene `Instance` muss mit aktivierter `VK_EXT_debug_utils`-Erweiterung erstellt worden sein.
    
* Eine gültige `ILogger`-Instanz wird vorausgesetzt.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Der native Callback bleibt über die gesamte Lebensdauer des `VulkanDebugMessenger`-Objekts vor der Garbage Collection geschützt.
    
* **Invarianten**:
    
    * Ein ungebundener/zerstörter Messenger wird durch die Flagge `isDisposed` geschützt, um doppelten Teardown zu verhindern.
        

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Die Klasse implementiert das Standard-Lifecycle-Muster für Infrastrukturressourcen. Nach erfolgreicher Initialisierung arbeitet die Klasse vollständig ereignisgesteuert und führt außerhalb eingehender Vulkan-Callbacks keine periodischen Aufgaben aus:

1. **Initialization**: Konstruktor-Aufruf, Extension-Prüfung, Messenger-Erstellung.
    
2. **Runtime**: Passiver Empfang von Callbacks über `DebugCallback`.
    
3. **Dispose**: Geordnete Zerstörung des nativen Messengers und Freigabe von Ressourcen.
    

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Sie stellt sicher, dass der Messenger während der Laufzeit aktiv bleibt und beim Beenden der Engine sauber entfernt wird.

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Wird die Klasse nicht disposed, verbleibt der native Callback im Vulkan-Treiber, was beim Herunterfahren der Anwendung zu Zugriffsverletzungen (Access Violations) führen kann.

## 🐍 Pipeline

Nicht relevant.

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
graph TD
    App[Graphics Subsystem] -->|instanziiert / disposed| VulkanDebugMessenger[VulkanDebugMessenger]
    VulkanDebugMessenger .->|implementiert| IDisposable[IDisposable]
    VulkanDebugMessenger -->|verwendet| ExtDebugUtils[ExtDebugUtils]
    VulkanDebugMessenger -->|hält Handle| DebugUtilsMessengerEXT[DebugUtilsMessengerEXT]
    VulkanDebugMessenger -->|hält Referenz| CallbackDelegate[DebugUtilsMessengerCallbackFunctionEXT]
    VulkanDriver[Vulkan Driver / Runtime] -->|Ruft auf| CallbackDelegate
    CallbackDelegate -->|Leitet um| VulkanDebugMessenger
```

* **Interfaces**:
    
    * `System.IDisposable`
        
* **Systeme**:
    
    * `TKingEngine.Abstractions.Infrastructure.Logger`

---
