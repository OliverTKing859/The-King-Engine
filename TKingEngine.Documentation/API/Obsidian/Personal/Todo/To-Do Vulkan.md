

## 🌋 Code Refining — Vulkan Command System

- **1. Command Buffer State Management:** Recording-Zustand pro Handle verwalten und ungültige Zustandsübergänge verhindern.
    
- **2. Command Buffer Lifecycle:** Frame-Index, Disposal und zulässige Lebenszyklusoperationen absichern.
    
- **3. Recording State Model:** Zuständigkeit für Initial-, Recording-, Executable- und Pending-Zustände definieren.
    
- **4. Command Pool Ownership:** Ownership und Lebensdauer zwischen Command Pool und Command Buffers dokumentieren und absichern.
    
- **5. Disposal Order:** Sichere Freigabereihenfolge und Vermeidung doppelter Freigaben gewährleisten.
    
- **6. Command Pool Strategy:** Individuelles Reset gegenüber Pool-Reset anhand des Frame-Lebenszyklus evaluieren.
    
- **7. Command Recorder Scope:** Zuständigkeiten und mögliche spätere Aufteilung anhand tatsächlicher Komplexität bewerten.
    
- **8. Recorder API Consistency:** Doppelte Methodenvarianten und Logging-Verhalten vereinheitlichen.
    
- **9. Configurable Command Parameters:** Hardcodierte Binding-, Index-, Descriptor- und Push-Constant-Parameter überprüfen.
    
- **10. Recording Validation Boundaries:** Zustandsprüfungen zwischen Recorder und übergeordneter Frame-/Render-Verwaltung abgrenzen.
    
- **11. Logging Corrections:** Fehlerhafte String-Interpolation und Diagnoseausgaben korrigieren.
    
- **12. Push Constant Validation:** Größe, Offset, Shader-Stages und Pipeline-Layout-Kompatibilität absichern.
    
- **13. Viewport Compatibility:** Negative Viewport-Höhe und Vulkan-Versionsanforderungen überprüfen.
    
- **14. Diagnostic Strategy:** Sinnvolle, konsistente und performante Logging-Strategie festlegen.

### A. `VulkanCommandBuffer` — Zustandsverwaltung

1. Recording-Zustand pro Handle verwalten

Aktuell gibt es nur ein `bool isRecording`, obwohl `Handles` mehrere Command Buffers enthält. Wenn beispielsweise Buffer 0 aufgezeichnet wird, verhindert das Flag auch `Begin(1)`. Umgekehrt kann `End(1)` aufgerufen werden, obwohl tatsächlich Buffer 0 aufgezeichnet wird.

Refining-Ziel: Den Zustand dem jeweiligen Command Buffer zuordnen oder eine andere geeignete Zustandsverwaltung entwickeln.

2. Frame-Index und Objektlebenszyklus absichern

`Begin`, `End` und `Reset` greifen unmittelbar auf `Handles[frameIndex]` zu. Ungültige Indizes verursachen dadurch beispielsweise einen `IndexOutOfRangeException`. Auch nach `Dispose()` sind die Methoden nicht ausdrücklich gegen weitere Aufrufe geschützt.

Refining-Ziel: Einheitliche Vorbedingungen für Index, Disposal und gültige Zustandsübergänge festlegen.

3. Recording-Lebenszyklus eindeutig definieren

Die Klasse kennt aktuell nur Recording und Nicht-Recording. Vulkan unterscheidet jedoch unter anderem zwischen initialem, aufzeichnendem, aufgezeichnetem und ausstehendem Zustand (Pending).

Refining-Ziel: Festlegen, welche Zustände die Engine selbst verfolgt und welche durch Synchronisation beziehungsweise die aufrufende Frame-Verwaltung garantiert werden.

Wichtig: Ein Command Buffer darf nicht zurückgesetzt oder anderweitig unsicher wiederverwendet werden, solange seine vorherige Ausführung noch aussteht. Das lässt sich nicht allein mit einem `isRecording`-Flag absichern. Die Frame-Synchronisation muss das garantieren.

### B. `VulkanCommandPool` — Ressourcenverantwortung

- 4. Ownership und Lebensdauer dokumentieren: Der Pool besitzt die nativen Allokationsressourcen. Die zugehörigen Command Buffers müssen hinsichtlich ihrer Lebensdauer an diesen Pool gebunden bleiben.
    
- 5. Disposal-Reihenfolge prüfen: Der Pool darf nicht vorzeitig zerstört werden, während andere Objekte weiterhin seine Handles verwenden. Das Zerstören eines Command Pools gibt seine Command Buffers implizit frei. Werden diese anschließend zusätzlich über `FreeCommandBuffers` freigegeben, ist die Reihenfolge ungültig.
    
- 6. Pool-Strategie überprüfen: `ResetCommandBufferBit` erlaubt individuelles Zurücksetzen. Ob das die passende Strategie ist oder ein Pool-Reset für einen ganzen Frame effizienter wäre, sollte anhand des tatsächlichen Frame- und Allocation-Lebenszyklus entschieden werden.
    

### C. `VulkanCommandRecorder` — Befehlsaufzeichnung

- 7. Zuständigkeiten und Umfang prüfen: Der Recorder bündelt Render-Pass-, Pipeline-, Descriptor-, Buffer-, Viewport- und Draw-Kommandos. Das ist für einen schlanken Recorder vertretbar. Eine Aufteilung sollte erst erfolgen, wenn sich daraus ein echter Wartungs- oder Architekturvorteil ergibt.
    
- 8. Doppelte API-Varianten vereinheitlichen: `SetScissor` existiert einmal mit `Extent2D` und einmal mit `Rect2D`. Das kann beabsichtigt sein, sollte aber eine konsistente API und Logging-Strategie erhalten.
    
- 9. Hardcodierte Parameter überprüfen: Beispiele sind Binding 0, Descriptor Set 0, `VertexBit` bei Push Constants und `Uint32` als Standard-Index-Typ. Prüfen, welche Defaults sinnvoll sind und welche Parameter konfigurierbar sein sollten.
    
- 10. Zustandsverantwortung klar abgrenzen: Der Recorder prüft laut Dokumentation nicht, ob ein Buffer gerade aufgezeichnet wird, ob ein Render Pass aktiv ist oder ob die Pipeline zum aktuellen Zustand passt. Festlegen, ob das bewusst Aufgabe einer höheren Schicht bleibt oder ob ausgewählte Prüfungen notwendig sind.
    

### D. Zusätzliche technische Details

Diese Punkte sind kleiner, aber beim Code Refining ebenfalls sinnvoll:

- 11. Logging korrigieren: In `AllocateCommandBuffer()` wird `Count: {VulkanSynchronization.MaxFramesInFlight}` als normaler String ausgegeben. Ohne Interpolation erscheint der Platzhalter wörtlich statt der tatsächlichen Anzahl.
    
- 12. Push Constants absichern: `PushConstants` verwendet fest `ShaderStageFlags.VertexBit` und Offset `0`. Größe, Offset, Stage Flags und Pipeline-Layout-Kompatibilität müssen den Vulkan-Anforderungen entsprechen.
    
- 13. Viewport-Konfiguration prüfen: Der negative `Height`-Wert in `SetViewport` setzt die entsprechende Vulkan-Unterstützung voraus. Die gewählte Strategie sollte zur unterstützten Vulkan-Version und zum Graphics-Backend passen.
    
- 14. Logging und Diagnose vereinheitlichen: Nicht alle Recorder-Methoden protokollieren ihre Aufrufe. Prüfen, welche Diagnosen tatsächlich hilfreich sind, ohne unnötigen Trace-Overhead zu erzeugen.

---

## 🌋 Code Refining — Vulkan Core & Extensions

### VulkanExtensions

- **1. Exception-Safe Native Allocation:** Unmanaged Speicher bei teilweise fehlgeschlagener Allokation vollständig freigeben.
    
- **2. Pointer Array Validation:** Pointer, Array-Länge und Freigabevertrag absichern.
    
- **3. Extension Configuration:** Unbeabsichtigte Änderungen an Extension-Listen verhindern und Konfiguration zentralisieren.
    
- **4. Platform-Specific Extensions:** Plattformabhängige, optionale und verpflichtende Instance-/Device-Extensions unterscheiden.
    

### VulkanInstance

- **5. Instance Extension Validation:** Verfügbarkeit aktivierter Instance-Extensions vor der Instance-Erstellung prüfen.
    
- **6. Required vs. Optional Extensions:** Fehlerbehandlung und Verhalten bei fehlenden Extensions definieren.
    
- **7. Vulkan API Version Validation:** Konfigurierte Version validieren und mit der Runtime-Unterstützung abgleichen.
    
- **8. API Version Handling:** Versionskodierung und -abfrage zentralisieren und Silk.NET-Unterstützung prüfen.
    
- **9. Exception-Safe Instance Initialization:** Sämtliche temporären unmanaged Allokationen in einen abgesicherten Lebenszyklus integrieren.
    
- **10. Instance Lifecycle Validation:** Gültigen Handle, fehlgeschlagene Initialisierung und wiederholtes Dispose konsistent behandeln.
    
- **11. Native Object Ownership:** Ownership und Zerstörungsreihenfolge zwischen Instance, abhängigen Vulkan-Objekten und API-Referenzen dokumentieren.
    
- **12. Validation Layer Integration:** Layer-Verfügbarkeit, Aktivierung und optionale Debug-Funktionalität konsistent konfigurieren.
### `VulkanExtensions` — Speicherverwaltung und Konfiguration

1. Unmanaged Speicher gegen Fehler absichern

`ToPointerArray()` reserviert zuerst den äußeren Speicher und anschließend Speicher für jeden einzelnen String. Wenn eine Konvertierung zwischendurch fehlschlägt, können bereits angelegte Speicherbereiche zurückbleiben.

Refining-Ziel: Exception-sichere Allokation und vollständige Freigabe auch bei teilweise fehlgeschlagener Konvertierung.

2. Eingaben und Pointer-Lebenszyklus absichern

`FreePointerArray()` prüft weder, ob `ptr` null ist, noch, ob `length` gültig ist. Außerdem muss die Anzahl der Einträge exakt zu der ursprünglichen Allokation passen.

Refining-Ziel: Einen klaren Vertrag für gültige Pointer, Array-Länge und einmalige Freigabe definieren.

3. Extension-Konfiguration kapseln

`InstanceExtensions` und `DeviceExtensions` sind `static readonly` Arrays. Das verhindert eine Neuzuweisung der Array-Referenz, aber nicht das Ändern einzelner Einträge.

Refining-Ziel: Unbeabsichtigte Änderungen verhindern und klären, wie plattformspezifische, optionale und verpflichtende Extensions konfiguriert werden.

Ein weiterer Punkt: Die Namen `VK_KHR_win32_surface` und `VK_EXT_debug_utils` werden aktuell als Standard-Instance-Extensions geführt. Das ist für eine Windows-Konfiguration nachvollziehbar, aber langfristig sollte die Plattformabhängigkeit ausdrücklich modelliert werden, statt sie implizit in einer globalen Liste zu verstecken.

### `VulkanInstance` — Initialisierung und Lebenszyklus

### A. Extension- und Layer-Unterstützung

4. Verfügbarkeit der Instance-Extensions prüfen

Die Klasse prüft, ob die Validation Layers verfügbar sind. Für `InstanceExtensions` selbst ist im gezeigten Code keine entsprechende Verfügbarkeitsprüfung erkennbar.

Vulkan erwartet, dass aktivierte Extensions von der Runtime unterstützt werden. Fehlt eine erforderliche Extension, schlägt `CreateInstance` fehl.

Refining-Ziel: Unterstützte Extensions vor der Erstellung abfragen und fehlende Pflicht-Extensions mit einer aussagekräftigen Diagnose melden.

5. Pflicht- und optionale Extensions unterscheiden

Nicht jede Extension muss auf jeder Plattform zwingend aktiviert werden. Die Engine sollte unterscheiden zwischen:

- verpflichtenden Extensions, ohne die das Backend nicht starten kann;
    
- optionalen Extensions, deren Funktionalität bei fehlender Unterstützung deaktiviert wird;
    
- plattformspezifischen Extensions, die zur jeweiligen Window-/Surface-Integration gehören.
    

Das sollte langfristig zur Plattform- und Backend-Architektur passen.

### B. API-Version und Einstellungen

6. API-Version korrekt validieren

`CreateApiVersion()` prüft `VulkanMajorVersion` und `VulkanMinorVersion`, aber die Bedingung `VulkanMinorVersion < 0` kann bei einem nicht negativen Zahlentyp nie zutreffen.

Außerdem sollte die Version mit den tatsächlich unterstützten Vulkan-Versionen abgeglichen werden, anstatt jede formal zusammensetzbare Version als verfügbar anzunehmen.

7. Versionskodierung zentralisieren

Die manuelle Bitkodierung entspricht dem grundsätzlichen Vulkan-Schema. Für Lesbarkeit und Konsistenz sollte geprüft werden, ob die Versionsfunktionen von Silk.NET verwendet werden können und ob Instance- und Device-Versionen einheitlich behandelt werden.

### C. Unmanaged Speicher und Fehlerfälle

8. Exception-sichere Initialisierung gewährleisten

Die `finally`-Struktur gibt die String-Pointer und Arrays auch bei einem Fehler beim Erstellen der Instance frei. Das ist grundsätzlich gut.

Es bleibt jedoch eine Schwachstelle: Die beiden `StringToPtr()`-Aufrufe und `ToPointerArray()` finden teilweise vor dem `try` statt. Schlägt eine spätere Allokation fehl, können vorher reservierte Speicherbereiche unfreigegeben bleiben.

Refining-Ziel: Alle temporären nativen Allokationen in einen vollständig abgesicherten Lebenszyklus integrieren.

9. Fehlerzustände der Instance definieren

`Dispose()` zerstört `Handle` ohne vorherige Prüfung, ob eine gültige Instance vorhanden ist. Bei normaler Konstruktion wird `CreateInstance()` vorher aufgerufen; bei einem fehlgeschlagenen Konstruktor sollte die Klasse dennoch keinen undefinierten oder irreführenden Disposal-Zustand hinterlassen.

Refining-Ziel: Gültigkeit des Handles, wiederholtes Dispose und fehlgeschlagene Initialisierung konsistent behandeln.

10. Ownership explizit festlegen

`VulkanInstance` besitzt seinen nativen `Instance`-Handle. Die übergebene `Vk`-API-Referenz wird hingegen nur verwendet, nicht von dieser Klasse erzeugt.

Refining-Ziel: Eindeutig dokumentieren, welche Objekte die Klasse besitzt und welche von einer übergeordneten Komponente verwaltet werden. Insbesondere müssen abhängige Vulkan-Objekte vor ihrer Instance zerstört werden. 

---
# 🌋 Code Refining — Vulkan Device Architecture

## Device Context

- **1. Device Context Responsibilities:** Zuständigkeit von `VulkanDeviceContext` auf Bootstrap, API, Instance und Debug Messenger präzisieren.
    
- **2. Bootstrap Rollback:** Fehler während der Teilinitialisierung exception-sicher behandeln und bereits erstellte Objekte freigeben.
    
- **3. Context Disposal:** Disposal-Guard und sichere Zerstörungsreihenfolge implementieren.
    
- **4. API Ownership:** Ownership und Lebensdauer der Silk.NET-API-Referenz architektonisch festlegen.
    

## Physical Device

- **5. Physical/Logical Device Separation:** `VulkanPhysicalLogicalDevice` in getrennte Physical- und Logical-Device-Verantwortlichkeiten aufteilen.
    
- **6. GPU Selection Strategy:** GPU-Auswahl um eine nachvollziehbare Bewertungs- und Auswahlstrategie erweitern.
    
- **7. Device Extension Validation:** Unterstützung erforderlicher Device-Extensions vor der Logical-Device-Erstellung prüfen.
    
- **8. Hardware Capabilities:** GPU-Eigenschaften, Features, Queue Families und Surface-Anforderungen strukturiert erfassen.
    
- **9. Vulkan Query Error Handling:** Rückgabewerte relevanter Vulkan-Abfragen prüfen und Fehler diagnostizieren.
    

## Logical Device

- **10. Logical Device Creation:** Native Device-Erstellung, Queue-Create-Infos und Feature-Konfiguration kapseln.
    
- **11. Queue Management:** Graphics-/Present-Queues und Queue-Family-Indizes konsistent verwalten.
    
- **12. Logical Device Lifecycle:** `WaitIdle()`, Fehlerbehandlung und `Dispose()` absichern.
    
- **13. Device Dependency Management:** Abhängigkeiten und Zerstörungsreihenfolge zwischen Instance, Physical Device, Logical Device und nachgeordneten Ressourcen definieren.

## Refining-Befunde

### A. `VulkanDeviceContext` — Bootstrap und Ownership

- 1. Verantwortlichkeit präzisieren: Der Name `VulkanDeviceContext` ist aktuell etwas irreführend, da die Klasse weder das Physical Device noch das Logical Device verwaltet. Sie verwaltet die API-Referenz, Instance und Debug Messenger.
    
- 2. Konstruktor gegen Teilinitialisierung absichern: Schlägt die Erstellung des Debug Messengers fehl, bleiben bereits erstellte native Objekte möglicherweise bestehen. Der Bootstrap benötigt eine definierte Rollback-Strategie.
    
- 3. Disposal absichern: `Dispose()` besitzt keinen eigenen Disposal-Guard. Außerdem sollte die Zerstörungsreihenfolge ausdrücklich dokumentiert werden.
    
- 4. Ownership der API klären: `Vk.GetApi()` wird in dieser Klasse aufgerufen und `Api.Dispose()` ausgeführt. Damit besitzt der Context die API-Referenz in der aktuellen Implementierung. Diese Verantwortung sollte bei einem späteren Umbau erhalten bleiben oder bewusst neu zugewiesen werden.
    

### B. Physical Device — Hardware-Auswahl

- 5. GPU-Auswahl von der Device-Erstellung trennen: Physische GPU-Erkennung, Queue-Family-Suche und Hardwarebewertung gehören in den Physical-Device-Bereich.
    
- 6. Auswahlstrategie verbessern: Aktuell wird die erste kompatible GPU verwendet. Eine spätere Strategie sollte beispielsweise dedizierte GPUs, erforderliche Features und geeignete Queue Families bewerten können.
    
- 7. Device Extensions vorab prüfen: `VK_KHR_swapchain` wird bei der Logical-Device-Erstellung aktiviert, aber die Unterstützung durch das ausgewählte Physical Device wird in dem gezeigten Code nicht zuvor geprüft.
    
- 8. Hardware-Capabilities bündeln: Eigenschaften, Features, Queue Families und gegebenenfalls Surface-Unterstützung sollten nachvollziehbar zusammengeführt werden, damit spätere Renderer-Anforderungen die GPU-Auswahl beeinflussen können.
    
- 9. Vulkan-Ergebnisse prüfen: Die Rückgabewerte von `EnumeratePhysicalDevices` und `GetPhysicalDeviceSurfaceSupport` sollten im Hinblick auf Fehlerbehandlung und aussagekräftige Diagnosen überprüft werden.
    

### C. Logical Device — GPU-Ausführung

- 10. Native Device-Erstellung isolieren: Queue-Create-Infos, Feature-Konfiguration und Device-Extensions gehören in den Logical-Device-Bereich.
    
- 11. Queue-Verwaltung kapseln: Graphics Queue und Present Queue sollten zusammen mit ihren zugehörigen Family-Indizes konsistent bereitgestellt werden. Dabei können beide Queues derselben Family angehören.
    
- 12. Device-Lebenszyklus absichern: `WaitIdle()` und `Dispose()` sollten ungültige oder bereits freigegebene Zustände berücksichtigen. Die Rückgabewerte von `DeviceWaitIdle` sollten ebenfalls behandelt werden.
    
- 13. Abhängigkeiten eindeutig festlegen: Das Logical Device benötigt ein gültiges Physical Device und eine gültige Instance. Beim Zerstören müssen zuvor alle davon abhängigen Ressourcen freigegeben sein.

---

# 🌋 Code Refining — Vulkan Diagnostics

## Validation Layers

- 1. Vulkan Query Error Handling: Rückgabewerte beider `EnumerateInstanceLayerProperties`-Abfragen prüfen und Fehler sauber behandeln.
    
- 2. Layer Enumeration Robustness: Tatsächlich zurückgegebene Layer-Anzahl berücksichtigen und Änderungen zwischen den Abfragen robust behandeln.
    
- 3. Validation Layer Configuration: Die `Enabled`-Konfiguration vor unbeabsichtigter Mutation schützen.
    
- 4. Missing Layer Diagnostics: Fehlende Validation Layers nachvollziehbar diagnostizieren.
    
- 5. Validation Responsibility: Verfügbarkeit, Aktivierung und Build-Konfiguration klar voneinander trennen.
    

## Debug Messenger

- 6. Constructor Validation: Eingaben wie `Vk`, Instance-Handle und Logger auf Gültigkeit prüfen.
    
- 7. Extension Availability: Sicherstellen, dass `VK_EXT_debug_utils` für die Instance verfügbar und aktiviert ist.
    
- 8. Exception-Safe Initialization: Teilinitialisierung absichern und bei Fehlern bereits erworbene Ressourcen freigeben.
    
- 9. Callback Pointer Safety: Callback-Daten und native Message-Pointer defensiv behandeln.
    
- 10. Severity Mapping: Die Zuordnung aller relevanten Severity-Stufen bewusst definieren.
    
- 11. Callback Allocation Strategy: Unnötige Allokationen im Diagnose-Callback reduzieren, falls relevant.
    
- 12. Callback Thread Safety: Thread-Sicherheit des Loggers und sicheren Umgang mit Callback-Ausnahmen gewährleisten.
    
- 13. Messenger Lifecycle: Gültigkeit der Instance und sichere Zerstörungsreihenfolge sicherstellen.
    
- 14. Native Cleanup Error Handling: Rückgabewerte und Fehlerverhalten der relevanten Vulkan-Aufrufe prüfen.
    
- 15. Extension Wrapper Ownership: Ownership und Freigabe des `ExtDebugUtils`-Wrappers eindeutig festlegen.
    
- 16. Lifecycle Documentation: Dokumentation zu Initialisierung, Freigabe und unterstützten Fehlerfällen präzisieren.
    

## Optional: Erweiterte Diagnostik

- 17. Instance Creation Diagnostics: Prüfen, ob ein temporärer Debug-Callback über `pNext` während der Instance-Erstellung benötigt wird.


## `VulkanValidationLayers`

Die Klasse ist klein und hat eine klare Aufgabe: prüfen, ob die benötigten Validation Layers verfügbar sind.

|Nr.|Befund|Refining-Ziel|
|---|---|---|
|1|Rückgabewerte von `EnumerateInstanceLayerProperties` werden nicht geprüft.|Beide Abfragen auf Vulkan-Fehler prüfen.|
|2|Die Layer-Anzahl kann sich zwischen den beiden Abfragen ändern.|Den tatsächlich zurückgegebenen `layerCount` berücksichtigen und Änderungen robust behandeln.|
|3|`Enabled` ist ein öffentliches Array. `readonly` schützt nur die Referenz, nicht die Einträge.|Konfiguration vor unbeabsichtigter Mutation schützen.|
|4|Ein fehlender Layer ergibt nur `false`.|Optional diagnostizieren, welcher Layer fehlt, statt nur ein boolesches Ergebnis zurückzugeben.|
|5|Die Methode prüft nur Verfügbarkeit.|Die Verantwortung klar von der Aktivierung der Layer trennen.|

Besonders wichtig: `ArgumentNullException.ThrowIfNull(api)` ist bereits eine gute Eingabeprüfung. Das eigentliche Problem ist die fehlende Prüfung der nativen Vulkan-Ergebnisse. Wenn die erste Abfrage fehlschlägt, darf die Methode nicht so tun, als wäre die ermittelte Anzahl gültig.

Außerdem sollte die Methode nicht selbst entscheiden, ob Validation Layers aktiviert werden. Das gehört in die Initialisierungskonfiguration, beispielsweise abhängig von deinem Debug-/Release-Build oder den `VulkanSettings`.

## `VulkanDebugMessenger`

Hier liegt mehr Refining-Potenzial, weil die Klasse mit einem nativen Callback arbeitet und Ressourcen besitzt.

|Nr.|Befund|Refining-Ziel|
|---|---|---|
|6|`vkApi`, `vkInstance` und `logger` werden ohne Nullprüfung übernommen.|Konstruktor-Eingaben absichern.|
|7|`TryGetInstanceExtension` setzt voraus, dass die Extension für die Instance verfügbar ist.|Abhängigkeit zur Instance-Konfiguration und zur Extension-Aktivierung eindeutig definieren.|
|8|Der Konstruktor kann nach dem Laden der Extension bei der Messenger-Erstellung fehlschlagen.|Teilinitialisierung und Freigabe bereits erworbener Ressourcen absichern.|
|9|Die Callback-Funktion liest `callbackData->PMessage` ohne Prüfung der Pointer.|Native Callback-Eingaben defensiv behandeln.|
|10|Alle nicht als Error oder Warning erkannten Meldungen landen bei `Info`.|Severity-Zuordnung vollständig und bewusst definieren.|
|11|Die Callback-Funktion erzeugt bei jeder Meldung eine `List<string>` und kann Strings zusammensetzen.|Allokationen im Callback reduzieren, sofern das Logging-Aufkommen es erfordert.|
|12|`Dispose()` prüft `isDisposed`, aber nicht den Zustand der abhängigen Instance.|Lebensdauerabhängigkeiten und Zerstörungsreihenfolge festlegen.|
|13|Der Rückgabewert von `DestroyDebugUtilsMessenger` wird nicht geprüft.|Fehlerbehandlung gemäß API und verwendeter Silk.NET-Signatur überprüfen.|
|14|Die Extension wird in `Dispose()` freigegeben, obwohl sie aus der Instance geladen wurde.|Ownership und Freigabeverantwortung der Extension-Wrapper eindeutig festlegen.|
|15|Der Kommentar spricht von „driver reset“ als Cleanup-Szenario.|Dokumentation auf tatsächlich garantierte Lebenszyklusfälle begrenzen.|

## Architektur- und Lifecycle-Themen

Es gibt drei Punkte, die ich nicht nur als lokale Codeprobleme, sondern als Architekturentscheidungen für TKE behandeln würde.

- Validation-Konfiguration: `VulkanSettings`, die Instance-Erstellung und `VulkanValidationLayers` müssen dieselbe Konfiguration verwenden. So vermeidest du, dass Prüfung und tatsächliche Aktivierung auseinanderlaufen.
    
- Callback-Sicherheit: Vulkan kann Diagnosemeldungen aus unterschiedlichen Threads liefern. Dein Logger sollte solche Aufrufe sicher verarbeiten können. Der Callback sollte außerdem keine Exceptions nach außen gelangen lassen.
    
- Initialisierungsdiagnostik: Der Messenger wird erst nach der Instance-Erstellung angelegt. Damit kann er Meldungen aus der vorherigen Instance-Erstellung nicht erfassen. Ob du dafür einen temporären Callback über `pNext` bei `vkCreateInstance` verwenden möchtest, ist eine bewusste Erweiterungsentscheidung und kein zwingendes Refactoring.

---

# 🌋 Code Refining — Vulkan Render Pass

## Render Pass Configuration

- 1. Initial Layout Policy: Bewusste Strategie für `InitialLayout = Undefined` und das Verwerfen vorheriger Image-Inhalte festlegen.
    
- 2. Swapchain Layout Ownership: Verantwortung für `FinalLayout = PresentSrcKhr` und Swapchain-spezifische Layouts klar definieren.
    
- 3. Subpass Dependency Validation: Stage-Masks und Access-Masks anhand des tatsächlichen Attachment-Workflows überprüfen.
    
- 4. Presentation Synchronization: Render-Pass-Dependencies von Acquire-/Present-Synchronisation durch Semaphores und Fences trennen.
    
- 5. Attachment Access Configuration: Access-Masks und Attachment-Zugriffe konsistent konfigurieren.
    
- 6. Render Pass Base Design: Den einfachen Single-Color-Attachment-Fall als stabile Grundlage beibehalten.
    

## Resource Lifecycle

- 7. Constructor Validation: `Vk`, Device, Logger und Render-Pass-Konfiguration auf Gültigkeit prüfen.
    
- 8. Attachment Format Validation: Sicherstellen, dass das gewählte Format zum vorgesehenen Swapchain- und Rendering-Workflow passt.
    
- 9. GPU Usage Safety: Sicherstellen, dass der Render Pass vor der Zerstörung nicht mehr von ausstehenden GPU-Arbeiten verwendet wird.
    
- 10. Resource Dependency Order: Abhängigkeiten zwischen Render Pass, Framebuffers, Graphics Pipelines und Command Buffers dokumentieren und berücksichtigen.
    
- 11. Vulkan Error Handling: Fehlerbehandlung und Logging mit den übrigen Vulkan-Ressourcenwrappern vereinheitlichen.
    
- 12. Handle Lifecycle: Ungültige Handles und Zugriffe nach `Dispose()` konsistent behandeln.
    

## Future Rendering Architecture

- 13. Render Pass Configuration Design: Eine erweiterbare Konfiguration für Attachments, Load-/Store-Operationen und Layouts planen.
    
- 14. Depth and Stencil: Depth-/Stencil-Attachments bei Bedarf integrieren.
    
- 15. MSAA and Resolve: Multisampling und Resolve Attachments bei Bedarf integrieren.
    
- 16. Advanced Rendering Paths: HDR und Deferred Rendering als eigenständige Erweiterungen des Rendering-Workflows planen.
    
- 17. Dynamic Rendering Evaluation: Klassische Render Passes und Vulkan Dynamic Rendering im Kontext der TKE-Renderer-Architektur vergleichen.

## Render-Pass-Konfiguration und Synchronisation

|Nr.|Befund|Refining-Ziel|
|---|---|---|
|1|`InitialLayout = Undefined` verwirft den vorherigen Inhalt der Swapchain-Image.|Bewusst festlegen, ob der vorherige Bildinhalt immer verworfen werden darf.|
|2|`FinalLayout = PresentSrcKhr` koppelt den Render Pass an die Präsentation.|Die aktuelle Swapchain-spezifische Verantwortung klar dokumentieren.|
|3|Die Subpass-Dependency verwendet `ColorAttachmentOutputBit` als Quell- und Zielstufe.|Prüfen, ob Stage- und Access-Masks für den tatsächlichen Image-Zugriff und die verwendete Synchronisation korrekt sind.|
|4|Die Dependency kommentiert den Übergang von `PresentSrc`, bildet aber keine eigenständige Garantie für die Synchronisation mit der Presentation Engine.|Render-Pass-Abhängigkeiten von Semaphore-/Fence-Synchronisation sauber unterscheiden.|
|5|`AccessFlags.None` und `ColorAttachmentWriteBit` sind fest codiert.|Access-Masks mit dem tatsächlichen Attachment-Workflow abstimmen.|
|6|Es gibt nur ein Color Attachment und einen Subpass.|Den einfachen Basisfall stabil halten und Erweiterungen bei Bedarf ergänzen.|

Wichtig bei Punkt 4: Ein Render Pass ersetzt nicht die Synchronisation zwischen Acquire, Rendering und Present. Insbesondere muss das Warten auf die Verfügbarkeit des Swapchain-Images außerhalb dieser Attachment-Dependency korrekt geregelt sein.

## Ressourcenlebenszyklus und Fehlerbehandlung

|Nr.|Befund|Refining-Ziel|
|---|---|---|
|7|`vkApi`, `vkDevice` und `logger` werden ohne Eingabeprüfung übernommen.|Konstruktor-Eingaben absichern.|
|8|`swapchainImageFormat` wird ungeprüft übernommen.|Sicherstellen, dass das Format zum Swapchain- und Attachment-Konzept passt.|
|9|`Dispose()` verhindert doppelte Freigaben, prüft aber nicht, ob der Render Pass noch von ausstehenden GPU-Arbeiten verwendet wird.|GPU-Nutzung und Freigabe über die übergeordnete Synchronisationsarchitektur absichern.|
|10|Der Render Pass kann unabhängig von Framebuffers und Graphics Pipelines zerstört werden.|Ressourcenabhängigkeiten und sichere Zerstörungsreihenfolge dokumentieren.|
|11|`CreateRenderPass()` prüft den Vulkan-Rückgabewert bereits und protokolliert Fehler.|Bestehende Fehlerbehandlung beibehalten und mit den übrigen Vulkan-Wrappern vereinheitlichen.|
|12|`Handle` wird nach `Dispose()` auf `default` gesetzt.|Ungültige oder bereits freigegebene Handles auch in der restlichen Architektur konsequent behandeln.|

Bei Punkt 10 ist die zentrale Regel: Der Render Pass darf nicht mehr von laufenden GPU-Arbeiten verwendet werden, wenn er zerstört wird. Die konkrete Reihenfolge mit Framebuffers und Pipelines sollte anhand ihrer tatsächlichen Abhängigkeiten und der verwendeten Vulkan-API geprüft werden.

## Architektur und Erweiterbarkeit

Ein paar Dinge würde ich für TKE bewusst als spätere Architekturentscheidungen festhalten:

- Render-Pass-Konfiguration: Attachment-Formate, Load-/Store-Operationen und Layouts sollten später nicht über viele fest codierte Varianten verstreut sein.
    
- Feature-Ausbau: Depth/Stencil, MSAA und Resolve Attachments erst ergänzen, wenn der Renderer diese tatsächlich benötigt.
    
- HDR und Deferred Rendering: Das sind nicht einfach zusätzliche Felder dieser Klasse. Sie beeinflussen unter anderem Attachment-Formate, Pipeline-Kompatibilität und den gesamten Render-Workflow.
    
- Render Pass vs. Dynamic Rendering: Wenn du später eine moderne Vulkan-Rendering-Architektur evaluierst, solltest du prüfen, ob und wo klassische `VkRenderPass`-Objekte weiterhin sinnvoll sind. Das muss nicht jetzt entschieden werden.

---

# 🌋 Code Refining — Vulkan Graphics Pipeline

## Pipeline Layout & Shader Resources

- 1. Descriptor Set Layout Validation: Descriptor-Layout-Handles und die Konfiguration für leere oder belegte Layouts absichern.
    
- 2. Push Constant Configuration: Größe, Offset und Shader-Stages zentral konfigurieren und Gerätegrenzen prüfen.
    
- 3. Push Constant Stage Compatibility: Push-Constant-Range mit der tatsächlichen Shader-Verwendung abstimmen.
    
- 4. Pipeline Dependency Validation: Render Pass, Shader-Module und weitere erforderliche Handles validieren.
    
- 5. Shader Module Ownership: Ownership und Lebensdauer der Shader-Module gegenüber der Pipeline klar definieren.
    

## Resource Lifecycle & Error Handling

- 6. Exception-Safe Pipeline Initialization: Bei fehlgeschlagener Graphics-Pipeline-Erstellung bereits erzeugte Pipeline-Layouts freigeben.
    
- 7. Native String Cleanup: Den `main`-Entry-Point-Pointer auch bei Fehlern zuverlässig freigeben.
    
- 8. Pipeline Disposal: Idempotentes Dispose-Verhalten und eine konsistente Lebenszyklusstrategie definieren.
    
- 9. Invalid Handle Access: Zugriffe auf bereits freigegebene Pipeline- und Layout-Handles erkennbar behandeln.
    
- 10. GPU Usage Safety: Sicherstellen, dass Pipeline und Layout nicht mehr von ausstehenden GPU-Arbeiten verwendet werden, bevor sie zerstört werden.
    
- 11. Constructor Validation: API, Logger, Device und erforderliche Eingaben systematisch validieren.
    

## Graphics Pipeline State

- 12. Overlay Pipeline Configuration: Overlay-Verhalten und die Konfiguration von Culling und Blending sauber voneinander abgrenzen.
    
- 13. Depth/Stencil State: Das aktuelle Verhalten ohne Depth Testing dokumentieren und eine spätere Konfiguration vorbereiten.
    
- 14. Pipeline State Configuration: Rasterization, Topology, Multisampling und Blending erweiterbar konfigurieren.
    
- 15. Dynamic State Contract: Sicherstellen, dass Viewport und Scissor vor den Draw Calls gesetzt werden.
    
- 16. Front Face & Coordinate Convention: Winding-Order und Culling mit der Koordinaten- und Viewport-Konvention abgleichen.
    
- 17. Pipeline Cache: Nutzung eines Vulkan-Pipeline-Caches für wiederholte Erstellung und mögliche Persistenz evaluieren.
    

## Future Rendering Architecture

- 18. Descriptor Resource System: Descriptor Pools und Descriptor Sets in die Ressourcenarchitektur integrieren.
    
- 19. Shader Resource Binding: Uniform Buffers, Storage Buffers, Texturen und Material-Bindings planen.
    
- 20. Advanced Pipeline States: Depth, MSAA, HDR und weitere Rendering-Pfade bei Bedarf ergänzen.
    
- 21. Pipeline Creation Strategy: Pipeline-State-Konfiguration und Erstellungsstrategie mit der zukünftigen Graphics-Abstraktion abstimmen.
    
- 22. TODO Documentation Cleanup: Bereits implementierte Teilfunktionen aus den alten TODO-Kommentaren entfernen oder präzisieren.

## Pipeline Layout und Shader-Ressourcen

|Nr.|Befund|Refining-Ziel|
|---|---|---|
|1|`SetLayoutCount = 1` wird fest vorgegeben und `descriptorSetLayout` ungeprüft übernommen.|Gültigkeit und Konfiguration des Descriptor Set Layouts prüfen; auch einen absichtlich leeren Layout-Fall berücksichtigen.|
|2|`PushConstantRangeCount = 1` und `Size = 192` sind fest codiert.|Push-Constant-Größe, Offset und Shader-Stages zentral konfigurieren und gegen die Gerätegrenzen prüfen.|
|3|Die Push Constants sind nur für `VertexBit` freigegeben.|Die Stage-Zuordnung an die tatsächliche Verwendung in den Shadern koppeln.|
|4|`renderPass`, `vertexShader` und `fragmentShader` werden ohne erkennbare Eingabeprüfung verwendet.|Native Handles und erforderliche Abhängigkeiten validieren.|
|5|Die Shader-Module müssen beim Erstellen der Pipeline gültig sein; die Pipeline übernimmt aber nicht automatisch deren Lebensdauer.|Ownership und Freigabe der Shader-Module klar dokumentieren.|

Ein wichtiger Punkt zu deinem aktuellen Code: Der Kommentar sagt, das Layout sei derzeit leer, tatsächlich wird aber ein Descriptor Set Layout mit Anzahl `1` sowie eine Push-Constant-Range angelegt. Dokumentation und Implementierung stimmen hier nicht mehr überein.

## Fehlerbehandlung und Ressourcenlebenszyklus

Hier sehe ich die wichtigsten Refining-Punkte.

|Nr.|Befund|Refining-Ziel|
|---|---|---|
|6|Das Pipeline Layout wird vor der Graphics Pipeline erstellt. Schlägt die zweite Erstellung fehl, bleibt das Layout bestehen.|Konstruktor-Initialisierung exception-sicher machen und Teilressourcen bei Fehlern freigeben.|
|7|`SilkMarshal.StringToPtr("main")` wird vor der Pipeline-Erstellung aufgerufen.|Den nativen String-Pointer auch bei Exceptions zuverlässig freigeben.|
|8|`Dispose()` besitzt keinen `isDisposed`-Guard.|Den Lebenszyklus explizit und konsistent absichern.|
|9|`Handle` und `Layout` werden nach der Freigabe zurückgesetzt, Zugriffe auf die Klasse bleiben aber möglich.|Verhalten nach `Dispose()` festlegen und ungültige Zustände erkennbar machen.|
|10|Die Pipeline wird vor dem Layout zerstört.|Diese Reihenfolge beibehalten und die GPU-Nutzung vor der Zerstörung absichern.|
|11|Eingaben wie `vkApi`, `logger` und native Handles werden nicht systematisch geprüft.|Einheitliche Validierungsregeln für Vulkan-Ressourcenwrapper definieren.|

Punkt 6 ist besonders wichtig: Wenn `CreatePipelineLayout()` erfolgreich ist und `CreateGraphicsPipeline()` danach eine Exception wirft, wird der Konstruktor nicht abgeschlossen. Du kannst dich dann nicht darauf verlassen, dass `Dispose()` automatisch aufgerufen wird. Das bereits erzeugte native Pipeline Layout muss explizit in der Fehlerbehandlung berücksichtigt werden.

Auch Punkt 7 ist konkret: `SilkMarshal.Free()` steht erst nach dem `fixed`-Block. Eine Exception während der Pipeline-Erstellung überspringt diesen Aufruf. Eine `try/finally`-Strategie sollte den Pointer zuverlässig freigeben.

## Graphics Pipeline State

|Nr.|Befund|Refining-Ziel|
|---|---|---|
|12|`overlayPipeline` beeinflusst sowohl Backface Culling als auch Alpha-Blending.|Festlegen, ob Overlay wirklich ein eigener Pipeline-Typ ist oder ob Rasterization und Blending separat konfiguriert werden sollen.|
|13|Depth-/Stencil-State ist nicht angegeben.|Das aktuelle Verhalten ohne Depth Testing bewusst dokumentieren und später konfigurierbar machen.|
|14|Rasterization, Multisampling, Topology und Color Blending sind fest codiert.|Eine klar abgegrenzte Pipeline-State-Konfiguration vorbereiten.|
|15|Viewport und Scissor sind bereits dynamische Zustände.|Sicherstellen, dass beide vor dem Draw korrekt gesetzt werden; die Pipeline muss dafür nicht allein wegen einer Fenstergrößenänderung neu erstellt werden.|
|16|`FrontFace.CounterClockwise` und `CullModeFlags.BackBit` gelten für normale Pipelines.|Die Winding-Order mit dem Vertex-/Koordinatensystem und der Viewport-Konvention abgleichen.|
|17|Der Pipeline-Cache ist nicht angebunden (`default`).|Pipeline-Cache erst dann integrieren, wenn Erstellungskosten und Persistenzstrategie relevant werden.|

Bei `overlayPipeline` würde ich nicht sofort eine neue Klasse einführen. Erst einmal sollte klar sein, ob sich künftig nur einzelne Zustände unterscheiden oder ob Overlays tatsächlich einen anderen Rendering-Pfad bekommen.

## Architektur und spätere Erweiterungen

Deine TODO-Kommentare enthalten bereits viele sinnvolle Ziele. Allerdings sind einige Funktionen im aktuellen Code schon teilweise vorhanden:

- Descriptor Set Layout: wird bereits an den Konstruktor übergeben und beim Pipeline Layout eingebunden.
    
- Push Constants: eine Vertex-Shader-Range von 192 Bytes ist bereits konfiguriert.
    
- Dynamic Viewport & Scissor: beide Zustände sind bereits aktiviert.
    
- Depth Testing: ist derzeit nicht konfiguriert und damit nicht als aktiver Depth-Test eingerichtet.
    

Die späteren Erweiterungen – Descriptor Pools, Descriptor Sets, Uniform-/Storage-Buffer, Texturen, Materialien, MSAA, HDR und mehrere Render-Pfade – würde ich weiterhin als Architekturziele führen, aber nicht mit den akuten Refining-Aufgaben vermischen.

---

# 🌋 Code Refining — Vulkan Renderer

## Frame Lifecycle & Synchronization

- 1. Fence-Reset-Fehlerpfade und Recovery nach fehlgeschlagenem Command Recording absichern.
    
- 2. Sichere Wiederverwendung der Render-Finished-Semaphoren unabhängig vom Graphics-Fence gewährleisten.
    
- 3. Submission-Typ und erforderliche Daten vor dem Frame-Recording validieren.
    
- 4. Fehlerbehandlung für Queue Submit und Present definieren.
    
- 5. Frame-Completion-Callbacks gegen Exceptions und doppelte Verarbeitung absichern.
    

## Swapchain & Frame Management

- 6. Image-Index und Swapchain-Image-/Framebuffer-Zuordnung validieren.
    
- 7. Acquire-Ergebnisse und ihre Auswirkungen auf Synchronisationszustände konsistent behandeln.
    
- 8. Image-Index nur bei gültigem Acquire-Ergebnis als gültig protokollieren.
    
- 9. Frame-Slot-Übergänge über Erfolgs-, Skip- und Fehlerpfade prüfen.
    
- 10. Zuständigkeit und Reihenfolge von Swapchain-Recreation, Framebuffer-Auswahl und Synchronisation klären.
    

## Draw Commands & Resource Binding

- 11. Descriptor-Set-Anforderungen jeder Pipeline absichern.
    
- 12. Descriptor-Reset-Lebensdauer mit GPU-Completion abstimmen.
    
- 13. Push-Constant-Größe, Alignment, Offset, Stage Flags und Shader-Layout validieren.
    
- 14. Scissor-State zwischen Overlay- und normalen Draws korrekt isolieren.
    
- 15. Indexed Draws, Indexformate, Counts und Offsets validieren.
    
- 16. Engine-Bindings und Vulkan-Ressourcen durch klare Validierungsregeln trennen.
    
- 17. Pipeline-Resolution, Caching und spätere Draw-Batching-Strategie überprüfen.
    

## Architecture & Diagnostics

- 18. Konstruktorabhängigkeiten validieren.
    
- 19. Main-Thread-/Rendering-Thread-Vertrag durchsetzen.
    
- 20. Diagnose-Logging und Frame-Timing konfigurierbar machen.
    
- 21. GPU-Completion und tatsächliche Presentation-Completion klar unterscheiden.
    
- 22. GPU-Matrixkonventionen mit Shadern und Pipeline-Layouts abgleichen.
    
- 23. Registrierung, Lebensdauer und Fehlerverhalten des Frame-Completion-Handlers festlegen.

## Frame Lifecycle und Synchronisation

P1

Fence-Reset und Fehlerpfade

`ResetFrameFence(currentFrame)` wird vor dem Command-Recording aufgerufen. Scheitert anschließend beispielsweise `pipelineResolver`, das Descriptor-Binding oder `vkCommandBuffer.End()`, wird der Fence möglicherweise nie durch eine erfolgreiche Queue-Submission signalisiert. Ein späterer Fence-Wait kann dadurch hängen.

TODO: Fehlerpfad und Recovery-Strategie für zurückgesetzte, aber nicht eingereichte Fences definieren.

P1

Presentation-Semaphore-Lebensdauer

`RenderFinishedSemaphores[currentFrame]` wird anhand des Frame-Slots wiederverwendet. Der Fence der Graphics-Submission bestätigt jedoch nicht automatisch, dass die Presentation Engine das Semaphore-Wait bereits konsumiert hat.

TODO: Sichere Wiederverwendung der Render-Finished-Semaphoren unabhängig vom bloßen Abschluss der Graphics-Submission gewährleisten.

P1

Submission vor der Zustandsänderung validieren

Der Typcheck `submission is not RecordingGraphicsSubmission` erfolgt erst nach Fence-Reset, Command-Buffer-Beginn und Render-Pass-Beginn.

TODO: Submission-Typ und erforderliche Daten vor dem Start des Frame-Recordings validieren.

P2

Fehler bei Queue-Submit und Present

Bei fehlgeschlagenem `QueueSubmit()` oder `QueuePresent()` wird eine Exception geworfen. Der Renderer definiert aber nicht selbst, wie der Frame-Slot, die Synchronisationsobjekte und die laufende Engine danach behandelt werden.

TODO: Fatalen Vulkan-Fehler, überspringbaren Frame und erforderlichen Renderer-Neustart klar unterscheiden.

P2

Frame-Slot- und Callback-Zustände

`submittedFrameIds[currentFrame]` wird nach dem Fence-Wait verarbeitet. Wirft `frameCompleted` eine Exception, wird die ID nicht auf `null` gesetzt und kann beim nächsten Aufruf erneut verarbeitet werden.

TODO: Callback-Fehlerverhalten und genau-einmalige Verarbeitung abgeschlossener Frame-IDs festlegen.

## Swapchain und Frame-Verarbeitung

- TODO 6 – Image-Index absichern: `imageIndex` wird für den Zugriff auf `activeFrameBuffer.Framebuffers` verwendet. Die Zuordnung zwischen Swapchain-Images und Framebuffern sowie die Indexgrenzen absichern.
    
- TODO 7 – Acquire-Ergebnisse korrekt behandeln: `Timeout`, `ErrorOutOfDateKhr` und erfolgreiche Akquisition haben unterschiedliche Auswirkungen auf Semaphore und Frame-Zustand. Die jeweiligen Übergänge nachvollziehbar halten.
    
- TODO 8 – Ungültigen Image-Index nicht protokollieren: Der Diagnose-Log liest `imageIndex`, bevor das Ergebnis von `AcquireNextImage()` ausgewertet wird. Bei einem Fehler oder Timeout ist der ausgegebene Wert möglicherweise nicht gültig. Nur bei einem gültigen Ergebnis als erworbenen Index behandeln und protokollieren.
    
- TODO 9 – Frame-Slot-Wechsel vereinheitlichen: Prüfen, ob alle Pfade für erfolgreiche Präsentation, Timeout, Swapchain-Invalidierung und Fehler den Frame-Zähler konsistent behandeln. Insbesondere bei frühen Returns darf die Synchronisationslogik nicht versehentlich aus dem Takt geraten.
    
- TODO 10 – Swapchain-Verantwortung klären: `TryResolveActiveFrame()` ruft `EnsureSwapchain()` vor der Image-Akquisition auf. Zuständigkeit und Reihenfolge von Swapchain-Recreation, Framebuffer-Auswahl und Synchronisation dokumentieren.
    

Ein wichtiger Unterschied: Bei `AcquireNextImage()` mit Timeout oder `ErrorOutOfDateKhr` wurde der Fence in diesem Code noch nicht zurückgesetzt. Das ist gut, weil diese frühen Returns den beschriebenen Fence-Reset-Fehler nicht unmittelbar verursachen.

## Draw Commands, Pipeline und Ressourcen

TODO 11 – Descriptor-Set-Kompatibilität

`descriptorManager.GetOrCreate()` wird nur ausgeführt, wenn `binding.Resources` nicht `null` ist. Sicherstellen, dass jede Pipeline die benötigten Descriptor Sets erhält und keine Bindings aus einem früheren Zustand voraussetzt.

TODO 12 – Descriptor-Reset-Lebensdauer

`descriptorManager.Reset(currentFrame)` erfolgt nach dem Fence-Wait. Die Reset-Strategie muss garantieren, dass keine Descriptor Sets zurückgesetzt werden, die noch von GPU-Arbeit verwendet werden.

TODO 13 – Push Constants validieren

`VulkanTransformPushConstants` enthält Model-, View- und Projection-Matrizen. Größe, Alignment, Shader-Layout, Offset und Stage Flags mit dem Pipeline Layout abgleichen.

TODO 14 – Scissor-State isolieren

Overlay-Draws setzen eine eigene Scissor-Region. Sicherstellen, dass nachfolgende Draws ihren korrekten Scissor-State setzen, statt unbeabsichtigt die Overlay-Region weiterzuverwenden.

TODO 15 – Indexed Draws absichern

`ElementCount`, `IndexCount`, `IndexOffset`, `VertexOffset` und `IndexFormat` validieren. Außerdem klären, ob bei einem vorhandenen Index-Buffer mit `IndexCount == 0` tatsächlich ein nicht-indizierter Draw erfolgen soll.

TODO 16 – Engine- und Backend-Bindings trennen

Die Casts von `GraphicsBufferBinding` zu `VulkanBuffer` sind Vulkan-spezifische Grenzen. Regeln für inkompatible Buffer, fehlende Bindings und ungültige Draw-Daten festlegen.

TODO 17 – Pipeline-Auflösung optimieren

`pipelineResolver` wird für jeden Draw aufgerufen. Prüfen, wie Pipeline-Caching und unnötige Pipeline-Wechsel vermieden werden können. Draw Sorting und Batching sind spätere Optimierungen, keine Voraussetzung für die grundlegende Stabilität.

## Konstruktor, Threading und Diagnose

- TODO 18 – Konstruktorvalidierung: Referenzabhängigkeiten wie `vkApi`, `khrSwapchain`, `vkSwapchainManager`, `vkCommandBuffer`, `vkCommandRecorder`, `vkSynchronization`, `pipelineResolver`, `descriptorManager` und `logger` validieren.
    
- TODO 19 – Threading-Vertrag: Die Dokumentation verlangt den Rendering-Thread. Prüfen, wie dieser Vertrag in TKE durchgesetzt wird, insbesondere bei Queue-Zugriffen und Präsentation.
    
- TODO 20 – Logging und Timing: Die Methode `LogDiagnosticTiming()` und die ausführlichen Trace-Meldungen sollten für Release- und Diagnosebetrieb konfigurierbar sein. Den tatsächlichen Performance-Einfluss messen.
    
- TODO 21 – Frame-Completion-Semantik: Dokumentieren, dass die Frame-ID anhand des Graphics-Fences als GPU-seitig abgeschlossen betrachtet wird. Das ist nicht gleichbedeutend mit dem Abschluss der Präsentation auf dem Bildschirm.
    
- TODO 22 – Matrixkonventionen: `ToGpuMatrix()` überträgt die Matrizenwerte in einen GPU-kompatiblen Typ. Reihenfolge, Transposition, Speicherlayout und Shader-Konventionen gemeinsam validieren.
    
- TODO 23 – Completion-Handler-Lebensdauer: `BindFrameCompletionHandler()` erlaubt genau einen Handler. Festlegen, wann er registriert wird, wie seine Lebensdauer endet und wie mit Fehlern im Callback umgegangen wird.

---

# `VulkanBuffer`

Priorität: Hoch — besonders Ressourcenlebenszyklus und Fehlerbehandlung.

## 🔧 TODO – VulkanBuffer

### 🔴 Ressourcenlebenszyklus & Fehlerbehandlung

- Konstruktor und `CreateBuffer()` ausfallsicher machen: Schlägt die Speicherallokation, das Binden, Mapping oder Kopieren fehl, müssen bereits erstellte Vulkan-Ressourcen freigegeben werden.
    
- `Dispose()`-Reihenfolge korrigieren: Den Buffer vor dem zugehörigen Device Memory zerstören (`DestroyBuffer` → `FreeMemory`).
    
- Sicherstellen, dass ein fehlgeschlagenes `MapMemory` oder eine Ausnahme beim Kopieren nicht zu einem dauerhaft gemappten Speicher führt.
    
- `UnmapMemory` über einen zuverlässigen Cleanup-Pfad absichern.
    
- Nach `Dispose()` die Handles zurücksetzen und den Zugriff auf die Ressource verhindern.
    

### 🟠 Speicher & Buffer-Konfiguration

- `FindMemoryType()` für verschiedene Speicheranforderungen und fehlende passende Memory Types robust gestalten.
    
- Speicheranforderungen anhand des tatsächlichen Verwendungszwecks definieren, statt für alle Buffer pauschal `HostVisibleBit | HostCoherentBit` anzufordern.
    
- `GraphicsBufferUsage` vollständig auf Vulkan-Usage-Flags abbilden; unbekannte Usage-Bits werden im Descriptor abgewiesen und nicht stillschweigend als Vertex-Buffer behandelt.
    
- Prüfen, ob `Descriptor.SizeInBytes` und die angeforderte Speichergröße mit den jeweiligen Vulkan-Anforderungen korrekt verwendet werden.
    

### 🟡 Validierung & Diagnostik

- `vkApi`, `vkDevice` und `vkPhysicalDevice` auf gültige Initialisierung prüfen.
    
- Rückgabewerte und Fehlerdiagnostik vereinheitlichen.
    
- Prüfen, ob `ReadOnlySpan<byte>` als initiale Buffer-Daten für alle vorgesehenen Buffer-Arten ausreicht.
    
- Logging für Erzeugung und Fehler konsistent halten.
    

Wichtige Befunde:

- Die Zerstörungsreihenfolge ist aktuell falsch. Vulkan-Objekte, die an Speicher gebunden sind, müssen vor diesem Speicher zerstört werden. Daher zuerst `DestroyBuffer`, danach `FreeMemory`.
    
- Wenn `CreateBuffer()` nach `CreateBuffer` erfolgreich ist, aber eine spätere Operation fehlschlägt, bleibt die bis dahin angelegte Ressource bestehen, weil der Konstruktor keine Rückabwicklung durchführt.
    
- `FindMemoryType()` verlangt derzeit host-sichtbaren und kohärenten Speicher. Für einen einfachen Staging-Buffer ist das eine plausible Wahl; für einen späteren GPU-residenten Vertex- oder Index-Buffer ist es aber keine allgemeingültige Speicherstrategie.
    
- `MapMemory` mappt nur `Descriptor.SizeInBytes`, während die Allokation auf `requirements.Size` basiert. Das ist nicht automatisch falsch, sollte aber als bewusstes Speicherintervall behandelt werden.
    

# `VulkanDescriptorManager`

Priorität: Hoch — Descriptor-Pools, Ressourcenlebensdauer und Fehler beim Initialisieren.

## 🔧 TODO – VulkanDescriptorManager

### 🔴 Initialisierung & Ressourcenlebenszyklus

- Konstruktor ausfallsicher machen: Bei einem Fehler während der Erstellung mehrerer Descriptor-Pools bereits erzeugte Pools und das Descriptor-Set-Layout freigeben.
    
- `vkApi` und `vkDevice` validieren.
    
- Sicherstellen, dass alle Descriptor-Sets und Pools vor dem Device zerstört werden.
    
- `Dispose()`-Verhalten und Handle-Zustände konsistent gestalten.
    

### 🟠 Descriptor-Pools & Kapazität

- `MaxDescriptorSets = 64` als Kapazitätsgrenze überprüfen und konfigurierbar gestalten, falls der Bedarf wächst.
    
- Descriptor-Pool-Kapazität und `MaxSets` gemeinsam mit den unterstützten Descriptor-Typen planen.
    
- Verhalten bei ausgeschöpftem Pool definieren: klare Diagnose, kontrollierte Erweiterung oder bewusste feste Grenze.
    
- `Reset(frameIndex)` nur ausführen, wenn die GPU die Descriptor-Sets dieses Frame-Slots nicht mehr verwendet.
    
- Sicherstellen, dass die Dictionary-Zuordnung beim Pool-Reset und bei der erneuten Erstellung konsistent bleibt.
    

### 🟠 Descriptor-Verträge & Bindings

- Die feste Zuordnung `set 0, binding 0, CombinedImageSampler` mit dem Pipeline- und Shader-Vertrag abgleichen.
    
- Den festen Textur-Key `"Albedo"` als Material-/Resource-Set-Vertrag dokumentieren oder später abstrahieren.
    
- Prüfen, ob `ShaderStageFlags.FragmentBit` den tatsächlichen Shader-Zugriffen entspricht.
    
- Vor dem Aktualisieren eines Descriptor-Sets Image-Layout, Image-View und Sampler auf gültige Lebensdauer und Kompatibilität prüfen.
    
- Sicherstellen, dass die Descriptor-Set-Layouts mit den Layouts der verwendeten Pipelines übereinstimmen.
    

### 🟡 Validierung & Architektur

- `GetOrCreate()` gegen ungültige oder bereits freigegebene Ressourcen absichern.
    
- Rückgabewerte und Fehlermeldungen einheitlich behandeln.
    
- Prüfen, ob `GraphicsResourceSet` als Dictionary-Key die gewünschte Identitäts- oder Gleichheitssemantik besitzt.
    
- Den Descriptor-Manager später für weitere Descriptor-Typen und mehrere Sets/Binds erweitern, ohne die aktuelle Minimalimplementierung unnötig zu überladen.
    

Wichtige Befunde:

- Teilweise fehlgeschlagene Konstruktion ist ein echtes Cleanup-Risiko. Wenn das Layout erstellt wurde und der dritte Pool fehlschlägt, wirft der Konstruktor eine Ausnahme, ohne Layout und bereits erstellte Pools aufzuräumen.
    
- `Reset()` leert den nativen Pool und anschließend das Dictionary. Diese Reihenfolge ist grundsätzlich sinnvoll, sofern der Frame-Slot tatsächlich nicht mehr von der GPU verwendet wird.
    
- `GetOrCreate()` prüft den `ImageView` und `Sampler` auf die erwarteten Vulkan-Typen. Das ist gut, deckt aber nicht automatisch ab, ob die referenzierten nativen Ressourcen noch gültig sind.
    
- Die feste Descriptor-Konfiguration ist für einen ersten Texturpfad völlig vertretbar. Sie sollte nicht allein deshalb sofort generalisiert werden; zuerst muss der Vertrag mit Pipeline und Shader stimmen.
    

# `VulkanImage`

Priorität: Hoch — insbesondere Upload-Synchronisation und Fehlerbehandlung.

## 🔧 TODO – VulkanImage

### 🔴 Ressourcenlebenszyklus & Fehlerbehandlung

- Konstruktor und `CreateImage()` ausfallsicher machen: Bei fehlgeschlagener Allokation oder beim Binden bereits angelegte Ressourcen freigeben.
    
- Sicherstellen, dass `Dispose()` das Image vor dem zugehörigen Device Memory zerstört (`DestroyImage` → `FreeMemory`).
    
- Den Upload-Pfad gegen teilweise fehlgeschlagene Initialisierung absichern.
    
- Sicherstellen, dass ein Command Buffer nach fehlgeschlagenem `BeginCommandBuffer`, `EndCommandBuffer` oder `QueueSubmit` korrekt behandelt und freigegeben wird.
    
- Nach `Dispose()` Handles zurücksetzen und weitere Ressourcenzugriffe verhindern.
    

### 🔴 Upload & Synchronisation

- Fehlerbehandlung für `QueueWaitIdle` ergänzen.
    
- Sicherstellen, dass Staging-Buffer und Upload-Command-Buffer erst freigegeben werden, nachdem ihre GPU-Nutzung beendet ist.
    
- Das Zusammenspiel von Command-Buffer-Freigabe und fehlgeschlagenem Upload-Signal-/Submit-Pfad prüfen.
    
- `QueueWaitIdle` als derzeitige einfache Synchronisationsstrategie dokumentieren und später durch eine effizientere Upload-Synchronisation ersetzen, falls erforderlich.
    
- Prüfen, ob Image-Layout-Transitions und Access-/Pipeline-Stage-Masks für alle vorgesehenen Upload-Pfade ausreichen.
    

### 🟠 Image-Konfiguration & Daten

- Das feste Format `R8G8B8A8Unorm` mit dem Image-Descriptor und dem tatsächlichen Pixelformat der Daten abgleichen.
    
- Prüfen, ob `data.Length` zur erwarteten Größe aus Breite, Höhe, Format und gegebenenfalls Mip-Levels passt.
    
- Leere Upload-Daten bewusst behandeln: Image ohne Upload nur zulassen, wenn der Vertrag dies vorsieht.
    
- Die festen Image-Eigenschaften (2D, eine Array-Layer-Ebene, eine Sample-Stufe) als bewusste Einschränkung dokumentieren.
    
- Prüfen, ob die angeforderte Mip-Level-Anzahl mit den tatsächlich hochgeladenen Daten und den erzeugten Mip-Levels übereinstimmt.
    

### 🟡 Architektur & Validierung

- `vkApi`, `vkDevice`, `physicalDevice`, `logger` und den zugehörigen `GraphicsDevice`-Vertrag konsistent validieren.
    
- `FindMemoryType()` und Speicheranforderungen auf zukünftige Image-Typen und Memory-Strategien vorbereiten.
    
- Upload-Command-Buffer-Lifecycle mit dem zentralen Vulkan-Command-System abgleichen.
    
- Fehlerdiagnostik und Vulkan-Result-Prüfungen vereinheitlichen.
    

Wichtige Befunde:

- Auch hier ist die Freigabereihenfolge aktuell falsch: `DestroyImage` muss vor `FreeMemory` erfolgen.
    
- Besonders wichtig: `BeginUploadCommand()` kann einen Command Buffer erfolgreich allokieren und anschließend bei `BeginCommandBuffer()` scheitern. In diesem Fall wird der Command Buffer nicht zurückgegeben und der `finally`-Block aus `Upload()` wurde noch nicht erreicht.
    
- `QueueWaitIdle` wird nicht auf seinen Rückgabewert geprüft. Außerdem ist es eine sehr grobe Synchronisationsstrategie: Sie funktioniert als einfacher Upload-Pfad, kann aber andere Arbeit auf derselben Queue ausbremsen.
    
- Das Image wird mit `MipLevels = Descriptor.MipLevels` erstellt, aber der Upload kopiert nur eine Ebene (`MipLevel = 0`). Weitere Ebenen werden nicht automatisch mit Bilddaten gefüllt oder generiert. Das muss mit dem Descriptor-Vertrag abgestimmt werden.
    
- Der Upload überspringt die Arbeit bei `data.IsEmpty`, lässt das Image aber trotzdem erstellen. Ob das zulässig ist, sollte eine bewusste Entscheidung sein.
    

## Reihenfolge für das spätere Code Refining

1. Fehlerfeste Ressourceninitialisierung und Freigabe bei Buffer, Descriptor-Manager und Image.
    
2. Upload-Command-Buffer und Synchronisation im Image-Pfad.
    
3. Memory-Type-Strategie und Buffer-/Image-Descriptor-Verträge.
    
4. Descriptor-Layout-Vertrag zwischen Resource Set, Pipeline und Shader.
    
5. Erst danach Erweiterungen wie zusätzliche Descriptor-Typen, weitere Image-Formate, Mip-Generierung und eine effizientere Upload-Pipeline.
    

---

# 4. `VulkanImageView`

Priorität: Hoch — Ressourcenabhängigkeiten und Konfigurationskonsistenz.

## 🔧 TODO – VulkanImageView

### 🔴 Ressourcenlebenszyklus

- Sicherstellen, dass Image Views vor dem zugehörigen Image zerstört werden.
    
- Den Ressourcenbesitz klären: Die Image View referenziert ein Image, sollte es aber nicht ungeplant selbst freigeben.
    
- Nach `Dispose()` den Handle zurücksetzen und weitere Verwendung verhindern.
    
- Gültigkeit des zugrunde liegenden `VulkanImage` vor der Erstellung und Verwendung prüfen.
    

### 🟠 Image-Konfiguration

- Das fest codierte Format `R8G8B8A8Unorm` aus der tatsächlichen Image-Konfiguration ableiten oder die Formatgleichheit verbindlich validieren.
    
- `ImageViewType.Type2D` und den festen Color-Aspect-Bereich mit dem Image-Descriptor abgleichen.
    
- Mip-Level- und Layer-Bereich gegen die tatsächlich erstellten Image-Eigenschaften validieren.
    
- `vkApi` und `vkDevice` auf gültige Initialisierung prüfen.
    

### 🟡 Fehlerbehandlung

- Vulkan-Ergebnisse und Fehlermeldungen konsistent behandeln.
    
- Die Lebensdauer der Image View mit Descriptor Sets und Samplern abstimmen.
    

Befund: Die Klasse erstellt eine Image View für ein als `VulkanImage` vorausgesetztes Objekt. Der Cast wird allerdings nicht explizit validiert; ein falscher Image-Typ führt zu einer `InvalidCastException`, statt zu einer gezielten Diagnose.

Das fest codierte Format ist momentan mit `VulkanImage.CreateImage()` konsistent, da beide `R8G8B8A8Unorm` verwenden. Es ist daher kein aktueller Formatfehler, sondern eine Wartungsabhängigkeit: Ändert sich das Image-Format, muss auch die View angepasst werden.

# `VulkanSampler`

Priorität: Mittel — momentan bewusst minimal, aber mit festen Sampler-Eigenschaften.

## 🔧 TODO – VulkanSampler

### 🟠 Descriptor-Abbildung

- Prüfen, ob `GraphicsSamplerDescriptor` alle derzeit verwendeten Sampler-Eigenschaften abbildet.
    
- Filter-Konfiguration vollständig und eindeutig auf Vulkan abbilden.
    
- Mipmap-Modus, Address Modes und LOD-Bereich anhand des neutralen Sampler-Vertrags definieren, statt sie dauerhaft fest zu codieren.
    
- Prüfen, ob die Kombination aus `MaxLod = float.MaxValue` und `MipmapMode.Linear` zur tatsächlich bereitgestellten Mip-Level-Anzahl passt.
    

### 🟡 Ressourcenlebenszyklus & Validierung

- `vkApi` und `vkDevice` validieren.
    
- Nach `Dispose()` den Handle zurücksetzen und weitere Verwendung verhindern.
    
- Sicherstellen, dass der Sampler nicht zerstört wird, während ihn noch GPU-Arbeit oder ein verwendetes Descriptor Set benötigt.
    
- Vulkan-Fehlerbehandlung und Diagnostik vereinheitlichen.
    
- Unbekannte Filterwerte weiterhin explizit ablehnen und diese Strategie bei neuen Filteroptionen beibehalten.
    

Befund: `ToVulkanFilter()` behandelt unbekannte Filterwerte bereits explizit. Das ist gut und sollte so bleiben.

Die anderen Eigenschaften — `Repeat` für alle drei Address Modes, lineare Mipmap-Filterung und der große maximale LOD-Wert — werden derzeit unabhängig vom Descriptor gesetzt. Das ist als erste Implementierung in Ordnung, sollte aber später mit dem neutralen API-Vertrag übereinstimmen.

Wichtig ist außerdem: Ein Sampler und eine Image View können in Descriptor Sets referenziert sein. Ihre Lebensdauer muss daher mit der Nutzung dieser Sets und der zugehörigen GPU-Arbeit abgestimmt sein.

# `VulkanVertexDescription`

Priorität: Mittel — Datenvalidierung und korrekte Übersetzung des Vertex-Layouts.

## 🔧 TODO – VulkanVertexDescription

### 🟠 Layout-Validierung

- Sicherstellen, dass `Stride` und `Offset` gültig und für die Zielplattform bzw. das Vertex-Format geeignet sind.
    
- Prüfen, ob jedes Element vollständig innerhalb des Vertex-Strides liegt.
    
- Doppelte oder ungültige `Location`-Werte erkennen.
    
- Leere oder unvollständige Vertex-Layouts nach dem Graphics-Pipeline-Vertrag behandeln.
    
- Die erwarteten Component Counts für alle unterstützten Formate eindeutig definieren.
    

### 🟠 Format-Abbildung

- Die unterstützten `MeshVertexElementFormat`-Werte vollständig dokumentieren.
    
- Prüfen, ob weitere Formate benötigt werden, etwa Float16, normalisierte Integer oder weitere gepackte Formate.
    
- Vertex-Attribute mit den tatsächlichen Shader-Input-Typen und -Locations abgleichen.
    
- Fehler bei nicht unterstützten Formaten und Component Counts mit verständlichen Diagnosen versehen.
    

### 🟡 Architektur & Performance

- Die Umwandlung von Vertex-Layouts bei Bedarf cachen, um wiederholte LINQ- und Array-Allokationen bei häufiger Pipeline-Erstellung zu vermeiden.
    
- Sicherstellen, dass `GraphicsVertexLayout` die Invarianten bereits validiert, sofern die Vulkan-Übersetzung darauf aufbauen soll.
    
- Die Trennung zwischen neutralem Vertex-Layout und Vulkan-spezifischer Beschreibung beibehalten.
    

Befund: Die Methode verwendet `checked` bei `Stride` und `Offset`, wodurch Überläufe bei der Umwandlung in `uint` nicht stillschweigend passieren. Das ist sinnvoll.

Die Abbildung unterstützt aktuell `Float32` und `UInt32` mit jeweils einem bis vier Komponenten. Andere Formate werden explizit abgelehnt. Das ist kein Fehler, solange diese Einschränkung zum aktuellen Engine-Vertrag passt.

Der wichtigste zusätzliche Prüfpunkt ist, dass ein gültiger Vulkan-Formatwert allein noch nicht garantiert, dass Layout, Stride, Offsets und Shader-Eingänge zueinander passen.

# Gemeinsame TODOs aus Teil 1 und Teil 2

Diese Punkte solltest du nicht in jeder Klasse separat lösen. Sie gehören eher in die übergreifende Ressourcenarchitektur.

## 🔧 TODO – Vulkan Resource Architecture

### 🔴 Ownership & Lebensdauer

- Einheitliche Regeln für die Zerstörungsreihenfolge gebundener Ressourcen definieren.
    
- Ressourcenabhängigkeiten festlegen: Descriptor Sets → Image Views/Sampler-Nutzung; Image Views → Images; Buffer/Images → gebundener Device Memory.
    
- Sicherstellen, dass GPU-verwendete Ressourcen erst nach Abschluss der betreffenden GPU-Arbeit freigegeben werden.
    
- Einheitliches Verhalten für `Dispose()`, Handle-Reset und Zugriffe nach der Freigabe definieren.
    
- Teilweise fehlgeschlagene Konstruktoren und Ressourceninitialisierungen zuverlässig zurückrollen.
    

### 🟠 Validierung & Konfiguration

- Neutrale Resource-Descriptoren auf gültige Werte und konsistente Größen prüfen.
    
- Vulkan-Formate und Usage-Flags aus dem neutralen Vertrag ableiten oder ihre Einschränkungen ausdrücklich validieren.
    
- Vulkan-Result-Prüfungen und Fehlerdiagnostik vereinheitlichen.
    
- Ressourcenreferenzen auf kompatible Backend-Typen und gültige Handles prüfen.
    

### 🟡 Zukunft

- Eine passende Strategie für Staging- und GPU-residenten Speicher entwickeln.
    
- Uploads perspektivisch ohne unnötige Queue-weite Wartezeiten organisieren.
    
- Descriptor-Verwaltung und Vertex-Layout-Übersetzung bei Bedarf für wiederholte Nutzung optimieren.
    
- Weitere Formate, Mip-Level, Descriptor-Typen und Sampler-Eigenschaften erst dann ergänzen, wenn der neutrale Graphics-Vertrag sie benötigt.
    

## Empfohlene Reihenfolge

1. Fehlerfeste Initialisierung und Freigabe — besonders bei `VulkanBuffer`, `VulkanImage` und `VulkanDescriptorManager`.
    
2. GPU-Synchronisation und Ressourcenlebensdauer — Uploads, Descriptor-Pools und Ressourcen, die noch verwendet werden.
    
3. Konfiguration und Validierung — Image-Format, Mip-Level, Sampler-Descriptoren und Vertex-Layouts.
    
4. Architektur und Optimierung — Speicherstrategie, Descriptor-Erweiterungen und Caching.
    

---

## 🔧 TODO – VulkanShaderBinary

### 🔴 Validierung & Shader-Bytecode

- `vkApi`, `vkDevice`, `shaderBinary` und `logger` im Konstruktor validieren.
    
- Sicherstellen, dass das Shader-Bytecode-Array nicht leer ist.
    
- Die Anforderungen an SPIR-V-Bytecode prüfen: Byteanzahl muss ein Vielfaches von 4 sein und der Code muss für `VkShaderModuleCreateInfo.PCode` korrekt ausgerichtet interpretierbar sein.
    
- Prüfen, ob `CompiledShaderArtifact` bereits die erforderliche Bytecode-Validierung übernimmt, um redundante Prüfungen zu vermeiden.
    
- Sicherstellen, dass `shaderBinary.Stage` und weitere Artefakt-Metadaten mit dem späteren Pipeline-Vertrag übereinstimmen.
    

### 🟠 Ressourcenlebenszyklus

- Nach `Dispose()` den Handle zurücksetzen und Zugriffe auf das freigegebene Shader-Modul verhindern.
    
- Sicherstellen, dass Shader-Module nicht zerstört werden, solange ihre Erstellung oder Verwendung in abhängigen Pipeline-Erzeugungsvorgängen noch läuft.
    
- Ownership zwischen `VulkanShaderBinary` und dem Pipeline-Erzeugungspfad eindeutig dokumentieren.
    
- Prüfen, ob die Pipeline-Erstellung Shader-Module nach erfolgreicher Pipeline-Erzeugung direkt freigeben darf oder ob sie anderweitig wiederverwendet werden.
    

### 🟡 Fehlerbehandlung & Diagnostik

- Vulkan-Result-Prüfungen und Fehlermeldungen mit den übrigen Vulkan-Ressourcen vereinheitlichen.
    
- Fehler bei ungültigen Artefakten von Fehlern bei `vkCreateShaderModule` unterscheiden.
    
- Erzeugungs- und Freigabe-Logging konsistent halten.
    
- Prüfen, ob `Bytecode.ToArray()` bei häufigen Shader-Erstellungen unnötige Speicherallokationen verursacht und ob eine sichere, temporäre Bytecode-Übergabe möglich ist.
    

## Meine wichtigsten Befunde

1. `Bytecode.ToArray()` erzeugt eine zusätzliche Kopie.

Das ist funktional in Ordnung und vereinfacht die Lebensdauer der Daten während des Vulkan-Aufrufs. Falls Shader häufig neu kompiliert oder Pipelines oft neu erstellt werden, kann sich eine spätere Optimierung lohnen. Ich würde das aber erst nach der Korrektheit angehen.

2. Die Bytecode-Größe sollte validiert werden.

`PCode` wird als `uint*` übergeben. Deshalb muss der Bytecode die erforderliche SPIR-V-Wortstruktur erfüllen; insbesondere muss die Byteanzahl durch vier teilbar sein. Ob diese Prüfung hier oder bereits beim Erzeugen von `CompiledShaderArtifact` stattfindet, sollte einmal zentral festgelegt werden.

3. `Dispose()` ist idempotent, aber der Handle bleibt gesetzt.

Der `isDisposed`-Guard verhindert eine doppelte Freigabe. Das Zurücksetzen des Handles und eine klare Strategie für Zugriffe nach `Dispose()` würden das Verhalten jedoch robuster und einheitlicher mit den anderen Vulkan-Ressourcen machen.

4. Die Ownership-Grenze ist sinnvoll.

Der Kommentar beschreibt ausdrücklich, dass diese Klasse die einzige Stelle ist, an der `VkShaderModule` erstellt wird. Diese Architekturregel würde ich beibehalten. Sie hilft dabei, Vulkan-spezifische Details aus Game-Code und internen, backend-neutralen Bereichen herauszuhalten.

---

## 🔧 TODO – VulkanSurface

### 🔴 Initialisierung & Validierung

- `vkApi`, `nativeWindow` und `logger` auf gültige Initialisierung prüfen; den `vkInstance` auf einen gültigen Handle prüfen.
    
- Sicherstellen, dass `GraphicsNativeWindowHandle` gültige und zur aktuellen Plattform passende Handles enthält.
    
- Konstruktor-Fehlerpfade überprüfen: Falls die Surface-Erstellung fehlschlägt, darf kein teilweise initialisiertes Objekt zurückbleiben.
    
- Fehlermeldungen für ungültige Handles, nicht unterstützte Plattformen und fehlende Extensions klar voneinander unterscheiden.
    

### 🔴 Extension- & Plattformmanagement

- Sicherstellen, dass `VK_KHR_surface` und `VK_KHR_win32_surface` vor der Instanzerstellung als benötigte Extensions aktiviert wurden.
    
- Prüfen, ob `TryGetInstanceExtension` lediglich die Extension-Dispatch-Tabelle lädt oder auch die tatsächliche Verfügbarkeit/Aktivierung absichert.
    
- Plattformabhängige Surface-Erstellung klar von der allgemeinen `VulkanSurface`-Verantwortung trennen, wenn weitere Plattformen hinzukommen.
    
- Die spätere Unterstützung für X11 und Wayland anhand der tatsächlichen Windowing-Abstraktion planen.
    
- Plattformabhängige Handles und Voraussetzungen zentral und konsistent mit `GraphicsNativeWindowHandle` definieren.
    

### 🟠 Ressourcenlebenszyklus & Ownership

- Die Lebensdauer der Surface an die zugehörige Vulkan-Instance koppeln und die Zerstörungsreihenfolge verbindlich festlegen.
    
- Sicherstellen, dass abhängige Swapchain-Ressourcen vor der Surface zerstört werden.
    
- Nach `Dispose()` den Handle zurücksetzen und Zugriffe auf die freigegebene Surface verhindern.
    
- Den Besitz der geladenen `KhrSurface`- und `KhrWin32Surface`-Dispatch-Objekte klären; nicht versehentlich gemeinsam genutzte API-Objekte freigeben.
    
- Den Lebenszyklus bei Fensterzerstörung, Fensterneuerstellung und Surface-Neuerstellung berücksichtigen.
    

### 🟡 Fehlerbehandlung & Diagnostik

- Vulkan-Result-Prüfungen und Fehlermeldungen vereinheitlichen.
    
- Prüfen, ob alle Fehlerpfade ausreichend diagnostische Informationen liefern.
    
- Logging bei Erstellung und Zerstörung konsistent halten.
    
- Dokumentation und tatsächliches Verhalten der Extension-Prüfungen abgleichen.
    

## Wichtige Befunde

1. Extension-Verfügbarkeit und Extension-Aktivierung sind nicht dasselbe.

Die Klasse ruft `TryGetInstanceExtension` für `KhrSurface` und `KhrWin32Surface` auf. Das ist jedoch nicht automatisch gleichbedeutend damit, dass die Extensions bei der Vulkan-Instanzerstellung aktiviert wurden. Das muss mit `VulkanInstance` abgeglichen werden. Die benötigten Extensions müssen beim Erstellen der Instance aktiviert sein, bevor die Surface-Erstellung sie verwenden kann.

2. Die Lebensdauer der Surface ist an mehrere andere Ressourcen gekoppelt.

Die korrekte Abhängigkeit lautet grundsätzlich:

1. Swapchain und abhängige Präsentationsressourcen freigeben.
    
2. `VkSurfaceKHR` zerstören.
    
3. Die zugehörige Vulkan-Instance zerstören.
    

Diese Reihenfolge sollte in der übergeordneten Ressourcenverwaltung abgesichert werden, statt allein auf Kommentare angewiesen zu sein.

3. Die Handle-Prüfung ist noch nicht vollständig.

Die Klasse prüft `Hwnd` und `HInstance` auf `null`. Ein vorhandener Wert garantiert allerdings nicht, dass das native Handle tatsächlich gültig ist oder noch zu einem lebenden Fenster gehört. Die konkrete Validierung sollte mit dem Vertrag von `GraphicsNativeWindowHandle` abgestimmt werden.

4. Die Plattformtrennung ist als Ausgangspunkt sinnvoll.

`CreateSurface()` entscheidet aktuell anhand des Betriebssystems und delegiert an `CreateWin32Surface()`. Für den derzeitigen Windows-Fokus ist das übersichtlich. Bei zusätzlicher Unterstützung von X11 oder Wayland sollte die plattformspezifische Implementierung nicht zu einer immer größeren zentralen Klasse anwachsen.

5. `Dispose()` ist bereits idempotent.

Der Guard verhindert die doppelte Zerstörung, und `Handle` wird nach der Freigabe zurückgesetzt. Das ist bereits gut gelöst. Ergänzend sollte geregelt werden, ob andere Objekte nach der Freigabe noch auf die Surface zugreifen können.

---


---

## 🔧 TODO – VulkanSynchronization

### 🔴 Initialisierung & Fehlerbehandlung

- Konstruktor ausfallsicher gestalten: Wenn die Erstellung eines Semaphors oder Fences fehlschlägt, müssen alle zuvor erstellten Synchronisationsobjekte freigegeben werden.
    
- `vkApi`, `vkDevice` und `logger` vor der Initialisierung validieren.
    
- Fehlerbehandlung für die Erstellung aller Synchronisationsobjekte vereinheitlichen.
    
- Sicherstellen, dass nach fehlgeschlagener Initialisierung kein teilweise aufgebauter Synchronisationszustand zurückbleibt.
    

### 🔴 Frame-Fence-Lifecycle

- Die Zustandsübergänge der Frame-Fences mit dem Renderer abstimmen: Wait → Reset → Queue Submit → GPU-Signal.
    
- Sicherstellen, dass eine zurückgesetzte Fence bei Fehlern vor einem erfolgreichen Queue Submit nicht zu einem dauerhaft blockierenden nächsten Frame führt.
    
- `WaitForFrameFence()` und `ResetFrameFence()` gegen ungültige Frame-Indizes und Zugriffe nach `Dispose()` absichern.
    
- Die unendliche Wartezeit bewusst beibehalten oder bei Bedarf eine diagnostisch begrenzte Wartevariante ergänzen.
    
- Den initialen Signaled-Zustand der Fences als bewusste Voraussetzung des Frame-Lifecycles dokumentieren.
    

### 🔴 Semaphore-Lifecycle & Präsentation

- Die Wiederverwendung von `RenderFinishedSemaphores` mit dem tatsächlichen Abschluss der Präsentationsoperation abstimmen.
    
- Prüfen, ob die Synchronisation allein über die Fence des Frame-Slots für eine sichere Wiederverwendung des Render-Finished-Semaphores ausreicht.
    
- Das Lebenszyklusmodell der `ImageAvailableSemaphores` mit Acquire-Ergebnis, Queue Submission und Frame-Slot-Wiederverwendung abgleichen.
    
- Verhalten bei `VK_TIMEOUT`, `VK_ERROR_OUT_OF_DATE_KHR` und `VK_SUBOPTIMAL_KHR` mit dem Renderer abstimmen.
    
- Sicherstellen, dass Semaphoren nicht erneut signalisiert oder zerstört werden, solange ihre vorherige Verwendung noch aktiv ist.
    

### 🟠 Ressourcenlebenszyklus & Ownership

- `Dispose()` gegen parallele oder nachfolgende Zugriffe absichern, sofern die Klasse nicht ausdrücklich auf einen einzelnen Render-Thread beschränkt ist.
    
- Nach `Dispose()` Handles zurücksetzen und weitere Synchronisationsoperationen verhindern.
    
- Sicherstellen, dass alle Synchronisationsobjekte vor der Zerstörung des logischen Devices freigegeben werden.
    
- Bei der Freigabe berücksichtigen, dass keine ausstehende GPU- oder Präsentationsoperation die Objekte mehr verwendet.
    

### 🟡 Frame-Verwaltung & Architektur

- `MaxFramesInFlight` mit der Frame-Slot-Verwaltung des Renderers konsistent halten.
    
- Prüfen, ob die festen drei Frame-Slots langfristig konfigurierbar sein sollen.
    
- Fehlerdiagnostik um Frame-Index und Synchronisationsobjekt-Rolle ergänzen.
    
- Dokumentation der tatsächlichen Zustandsübergänge und Fehlerpfade aktuell halten.
    

## Die wichtigsten Befunde

### 1. Konstruktor kann Vulkan-Objekte verlieren

Der Konstruktor erstellt pro Frame-Slot nacheinander zwei Semaphoren und eine Fence. Schlägt beispielsweise die Erstellung der zweiten Fence fehl, werden die zuvor erstellten Objekte nicht automatisch freigegeben.

Das sollte beim späteren Code Refining durch eine zuverlässige Rückabwicklung gelöst werden.

### 2. Fence-Reset und Queue Submission müssen zusammenpassen

Dein Renderer setzt die Fence nach erfolgreichem Swapchain-Acquire zurück und reicht anschließend die Arbeit ein. Wenn zwischen dem Reset und einem erfolgreichen `QueueSubmit` eine Ausnahme auftritt, bleibt die Fence unsignalisiert. Beim nächsten `WaitForFrameFence()` kann der Render-Thread dann unbegrenzt warten.

Das ist eine wichtige Schnittstelle zwischen `VulkanSynchronization` und `VulkanRenderer`. Die Fehlerbehandlung sollte daher nicht nur in einer der beiden Klassen betrachtet werden.

### 3. Render-Finished-Semaphoren benötigen besondere Aufmerksamkeit

Eine Fence signalisiert den Abschluss der zugehörigen GPU-Arbeit. Sie garantiert jedoch nicht automatisch, dass die Präsentations-Engine ein auf diese Arbeit folgendes `RenderFinishedSemaphore` bereits verbraucht hat.

Da dein Renderer die Semaphoren pro Frame-Slot wiederverwendet, muss dieses Wiederverwendungsmodell separat geprüft werden. Das ist ein zentraler Punkt für die spätere Synchronisationsüberarbeitung.

### 4. Frame-Indizes und Disposal sind nicht abgesichert

`WaitForFrameFence()` und `ResetFrameFence()` greifen direkt auf die Arrays zu. Ein ungültiger Index führt zu einem Arrayzugriffsfehler statt zu einer gezielten Argumentvalidierung. Außerdem gibt es keinen `ObjectDisposedException`-Schutz.

Das sind vergleichsweise einfache Verbesserungen, die sich gut gemeinsam mit den anderen Vulkan-Ressourcen vereinheitlichen lassen.

---

# 🌋 Vulkan Swapchain — Code Refining TODOs

## 🔴 Priorität 1 — Exception Safety & Ressourcen-Lebenszyklus

- **Framebuffer-Erstellung absichern:** Bei einem fehlgeschlagenen `vkCreateFramebuffer` alle zuvor erstellten Framebuffer freigeben.
    
- **Swapchain-Build absichern:** `Build()` muss bei Fehlern in jeder Aufbauphase bereits erstellte Ressourcen kontrolliert bereinigen.
    
- **Image-View-Erstellung absichern:** Bei einem Fehler während der Schleife alle zuvor erstellten Image Views freigeben.
    
- **Build-Zustand definieren:** Wiederholtes `Build()` ohne vorherige Bereinigung verhindern oder ausdrücklich unterstützen.
    
- **GPU-sichere Zerstörung gewährleisten:** Vor dem Zerstören von Framebuffern, Render Pass, Image Views und Swapchain sicherstellen, dass keine ausstehenden GPU-Arbeiten diese Ressourcen verwenden.
    
- **Recreation-Fehlerpfade definieren:** Berücksichtigen, dass eine erfolgreiche Erstellung mit `OldSwapchain` die alte Swapchain bereits unbrauchbar für neue Acquire-Aufrufe machen kann.
    
- **Abhängigkeiten korrekt zerstören:** Framebuffer → Render Pass → Image Views → Swapchain; abhängige Pipeline- und Command-Buffer-Nutzung ebenfalls berücksichtigen.
    
- **Native Handles und Zustände konsistent zurücksetzen:** Nach erfolgreichem Destroy keine veralteten Ressourcenreferenzen zurücklassen.
    

## 🟠 Priorität 2 — Validierung & robuste Konfiguration

- **Konstruktorparameter validieren:** Vulkan-API, Device, Render Pass, Image Views, Extent und Logger prüfen.
    
- **Framebuffer-Konfiguration validieren:** Gültige Breite/Höhe, gültiger Render Pass und passende Attachment-Anzahl sicherstellen.
    
- **Surface-Format-Auswahl absichern:** Leere Formatlisten erkennen und den Sonderfall eines einzelnen `VK_FORMAT_UNDEFINED`-Formats berücksichtigen, sofern die verwendete Vulkan-Version diesen Fall zulässt.
    
- **Present-Mode-Auswahl absichern:** Leere Listen erkennen und sicherstellen, dass ein ausgewählter Modus tatsächlich unterstützt wird.
    
- **Image-Anzahl validieren:** `MinImageCount + 1` gegen die gemeldeten Grenzen prüfen.
    
- **Image-Usage validieren:** `ColorAttachmentBit` und `TransferDstBit` gegen `SupportedUsageFlags` prüfen und nur notwendige, unterstützte Flags anfordern.
    
- **Composite Alpha validieren:** `OpaqueBitKhr` nur verwenden, wenn es unterstützt wird; andernfalls eine unterstützte Option auswählen.
    
- **Extent bei minimiertem Fenster behandeln:** Bei ungültiger beziehungsweise nullgroßer Fensterfläche den Aufbau verschieben.
    
- **Swapchain-Image-Retrieval robust machen:** Änderungen der Image-Anzahl und `Incomplete`-Ergebnisse beim zweiten Abruf berücksichtigen.
    
- **Render-Pass-Kompatibilität absichern:** Swapchain-Format, Render-Pass-Format, Framebuffer-Attachments und Pipeline-Kompatibilität gemeinsam prüfen.
    

## 🟡 Priorität 3 — Recreation & Zustandsverwaltung

- **Swapchain-Zustände definieren:** Uninitialized, Built, Destroyed und gegebenenfalls Failed/PartiallyBuilt eindeutig behandeln.
    
- **Recreation als kontrollierten Übergang umsetzen:** Alte und neue Ressourcen sowie Fehler während der Neuerstellung konsistent behandeln.
    
- **Ressourcenarrays konsistent zurücksetzen:** Images, Image Views und Framebuffer-Referenzen nach der Zerstörung korrekt leeren.
    
- **Gespeicherte** `**buildInfo**` **überprüfen:** Nur beibehalten, wenn die spätere Verwendung tatsächlich erforderlich ist.
    
- **Vulkan-Image-Eigentümerschaft dokumentieren:** Swapchain-Images nicht selbst zerstören; nur selbst erzeugte Image Views freigeben.
    
- **Threading-Vertrag definieren:** Swapchain-Build, Recreation und Destroy mit dem Renderer und der GPU-Synchronisation koordinieren.
    

## 🔵 Priorität 4 — Spätere Architektur & Erweiterungen

- **Swapchain als Ressourcen-Node weiterentwickeln:** Ownership von Swapchain, Image Views, Render Pass und Framebuffer klar definieren.
    
- **Manager auf Orchestrierung beschränken:** Der Manager steuert Rebuild/Destroy, während die Ressourcenklasse ihren eigenen Aufbau und Abbau kontrolliert.
    
- **Attachment-Konfiguration erweiterbar machen:** Depth/Stencil, MSAA und Resolve-Attachments bei Bedarf ergänzen.
    
- **HDR-Pfad vervollständigen:** HDR-Format, Color Space, Render Pass, Pipeline und Farbverarbeitung gemeinsam unterstützen.
    
- **Multi-Window/Multi-Swapchain vorbereiten:** Erst dann verallgemeinern, wenn ein konkreter Bedarf besteht.
    
- **RenderGraph-Integration später prüfen:** Ressourcenabhängigkeiten und Lebenszeiten zentral abbilden, wenn die Render-Architektur dafür bereit ist.
    
- **Logging vereinheitlichen:** Erfolgreiche Builds, ausgewählte Konfiguration und Fehler nachvollziehbar protokollieren, ohne unnötige Diagnoseausgaben im normalen Betrieb.

## `VulkanFrameBuffer`

### Auffälligkeiten

- Unvollständiger Rollback bei der Erstellung: Wenn beispielsweise der dritte von vier Framebuffern fehlschlägt, bleiben die bereits erstellten Framebuffer bestehen. Da der Konstruktor eine Exception wirft, erhält der Aufrufer keine vollständig initialisierte Instanz, über die er diese Ressourcen zuverlässig freigeben könnte.
    
- Fehlende Parameterprüfung: `vkApi`, `logger`, `imageViews`, `renderPass` und `extent2D` sollten vor dem Erstellen geprüft werden. Insbesondere müssen Breite und Höhe gültig sein.
    
- Render-Pass-Kompatibilität: Jeder Framebuffer wird mit genau einem Attachment erstellt. Das passt zu deinem aktuellen Color-Only-Render-Pass. Sobald Depth/Stencil oder MSAA hinzukommen, muss die Attachment-Konfiguration entsprechend erweitert werden.
    
- Lebenszyklus: `Dispose()` ist bereits idempotent. Nach dem Dispose sind die Handles und das Array zurückgesetzt. Es fehlt allerdings eine explizite Regel, dass die Framebuffer nicht mehr von ausstehenden GPU-Arbeiten verwendet werden dürfen.
    
- Begrifflichkeit: `VulkanFrameBuffer` und `FrameBuffer` sind verständlich, aber die Vulkan-Bezeichnung lautet `Framebuffer` – eine spätere Vereinheitlichung wäre sinnvoll, kein dringendes Problem.
    

## `VulkanSwapchain`

### Die wichtigsten Befunde

1. Build ist nicht ausfallsicher

`Build()` erstellt nacheinander Swapchain, Images, Image Views, Render Pass und Framebuffer. Schlägt ein späterer Schritt fehl, wird `Destroy()` nicht automatisch aufgerufen. Bereits angelegte native Ressourcen können zurückbleiben. Das betrifft auch eine fehlgeschlagene Image-View-Erstellung mitten in der Schleife.

2. Swapchain-Recreation muss als Transaktion betrachtet werden

`OldSwapchain` wird unterstützt, aber die gesamte Neuerstellung muss als kontrollierter Übergang behandelt werden. Vulkan kann die alte Swapchain bereits bei einem erfolgreichen `vkCreateSwapchainKHR`-Aufruf als nicht mehr für neue Acquire-Aufrufe nutzbar markieren. Ein späterer Fehler beim Aufbau der neuen Image Views oder Framebuffer bedeutet daher nicht automatisch, dass die alte Swapchain weiterhin normal verwendbar ist.

3. Abhängigkeiten und GPU-Nutzung

Die Reihenfolge in `Destroy()` ist grundsätzlich plausibel: Framebuffer → Render Pass → Image Views → Swapchain. Vor der Freigabe muss aber sichergestellt sein, dass keine ausstehenden GPU-Kommandos diese Ressourcen mehr verwenden. Das darf nicht allein aus der Tatsache abgeleitet werden, dass die CPU mit der Erstellung oder dem Dispose fertig ist.

4. Swapchain-Konfiguration braucht Validierung

`ChooseSurfaceFormat()` greift auf `formats[0]` zurück, ohne ein leeres Array abzufangen. Bei leeren Present-Mode-Listen wird außerdem stillschweigend `FIFO` gewählt, obwohl die Liste vorher validiert werden sollte. Auch `MinImageCount + 1`, Extent und die unterstützten `ImageUsageFlags` verdienen eine zentrale Prüfung.

## Weitere technische Punkte

- Extent bei minimiertem Fenster: `CurrentExtent` kann eine Breite oder Höhe von `0` liefern. Dann sollte der Manager den Aufbau verschieben, bis die Fenstergröße wieder gültig ist, statt eine nutzlose Swapchain zu erstellen.
    
- Unterstützte Image-Nutzung: `ColorAttachmentBit | TransferDstBit` wird immer angefordert. Vorher muss `caps.SupportedUsageFlags` geprüft werden. Wenn Transfer-Destination nicht unterstützt wird oder gar nicht benötigt wird, darf die Flag nicht einfach gesetzt bleiben.
    
- Composite Alpha: `OpaqueBitKhr` wird fest angenommen. Es sollte gegen `SupportedCompositeAlpha` geprüft und bei Bedarf eine unterstützte Alternative ausgewählt werden.
    
- Image-Retrieval: Der zweite `GetSwapchainImages`-Aufruf kann eine geänderte Bildanzahl melden. Ein `Incomplete`-Ergebnis sollte gegebenenfalls einen erneuten Abruf auslösen, statt grundsätzlich als fataler Fehler behandelt zu werden.
    
- Konfiguration und Zustand: Ein erneuter `Build()`-Aufruf ohne vorherige Bereinigung könnte Ressourcen überschreiben. Der Zustand sollte klar festlegen, ob die Instanz ungebaut, aufgebaut oder teilweise aufgebaut ist.
    
- Present Mode und Format: Die Auswahl ist bereits sinnvoll strukturiert. Leere Listen müssen aber erkannt werden. `ChooseSurfaceFormatWithHDR()` ist aktuell nur vorbereitet; HDR sollte erst aktiviert werden, wenn Swapchain-Format, Render-Pass und Pipeline zusammenpassen.
    
- Besitzverhältnisse: Die Swapchain-Images gehören dem Vulkan-Treiber. Du darfst ihre Image Views zerstören, aber nicht die Swapchain-Images selbst mit `DestroyImage()` freigeben.
    
- Gespeicherte Konfiguration: `buildInfo` wird zugewiesen, im gezeigten Code danach aber nicht verwendet. Prüfe später, ob die gespeicherte Kopie wirklich gebraucht wird oder nur unnötigen Zustand erzeugt.

# 🌋 Vulkan Swapchain Manager — Code Refining TODOs

## 🔴 Priorität 1 — Recreation & Fehlerzustände

- **Recreation ausfallsicher machen:** Fehler in `QueryBuildInfo()`, Swapchain-Erstellung oder abhängigen Ressourcen dürfen keinen unklaren aktiven Zustand hinterlassen.
    
- **Swapchain-Zustände definieren:** Gültig, minimiert, Recreation ausstehend, Recreation fehlgeschlagen und disposed eindeutig unterscheiden.
    
- **Fehler nach** `**vkCreateSwapchainKHR**` **mit** `**OldSwapchain**` **behandeln:** Berücksichtigen, dass die alte Swapchain nach erfolgreicher Neuerstellung nicht mehr für neue Acquire-Aufrufe verwendet werden kann.
    
- **Partielle neue Swapchain bereinigen:** Schlägt `VulkanSwapchain.Build()` fehl, alle bereits erzeugten Ressourcen einschließlich des nativen Handles kontrolliert freigeben.
    
- **Alte Ressourcen konsistent freigeben:** Die Lebensdauer von altem Swapchain-Objekt, Handle und abhängigen Ressourcen eindeutig verwalten.
    
- `**DeviceWaitIdle**`**-Ergebnisse prüfen:** Bei Recreation und Dispose Fehlerzustände behandeln, statt unbesehen von abgeschlossener GPU-Nutzung auszugehen.
    
- **Dispose absichern:** Doppelte Freigabe verhindern und den Zustand auch bei Fehlern während der Bereinigung nachvollziehbar halten.
    
- **Konstruktor-Fehlerpfade absichern:** Fehler beim Laden der Extensions oder beim initialen Swapchain-Build dürfen keine unverwalteten Ressourcen hinterlassen.
    

## 🟠 Priorität 2 — Thread-Sicherheit & Invalidierung

- **Resize-Zustand konsistent synchronisieren:** `pendingWidth`, `pendingHeight`, `IsMinimized` und `lastInvalidationTrigger` gemeinsam mit dem Invalidierungszustand schützen.
    
- **Dirty-Flag-Lebenszyklus prüfen:** Sicherstellen, dass während einer Recreation eintreffende Invalidierungen nicht verloren gehen und die zuletzt gültigen Dimensionen verarbeitet werden.
    
- **Render-Thread-Vertrag erzwingen oder absichern:** `EnsureSwapchain()`, Recreation und Ressourcenzerstörung müssen mit dem Render-Thread-Vertrag übereinstimmen.
    
- **Minimierung und Wiederherstellung robust behandeln:** Bei nullgroßem Fenster Rendering überspringen und nach Wiederherstellung eine Recreation sicherstellen.
    
- **Dispose gegen parallele Invalidierung schützen:** Nach dem Dispose dürfen keine neuen Recreation-Aufträge mehr angenommen oder ausgeführt werden.
    
- **Diagnosefelder konsistent behandeln:** Sequenznummern, Trigger-Quelle und Zeitstempel bei nebenläufigen Ereignissen zusammenhängend erfassen.
    

## 🟡 Priorität 3 — Surface-Abfragen & Build-Konfiguration

- **Alle Surface-Abfrageergebnisse prüfen:** Ergebnisse der Format- und Present-Mode-Abfragen bei beiden Abrufen auswerten.
    
- **Geänderte Abfrageanzahlen behandeln:** Tatsächlich gelieferte Array-Anzahlen übernehmen und `Incomplete`-Ergebnisse gegebenenfalls durch erneute Abfragen behandeln.
    
- **Surface-Capabilities validieren:** Vor dem Build sicherstellen, dass benötigte Extents, Formate, Present Modes und Image-Usage-Flags unterstützt werden.
    
- **Extension-Aktivierung sicherstellen:** Verfügbarkeit der Extension-Wrapper nicht mit der tatsächlichen Aktivierung bei Instance-/Device-Erstellung verwechseln.
    
- `**SwapchainBuildInfo**`**-Unveränderlichkeit prüfen:** Entscheiden, ob veränderbare Arrays ausreichend geschützt sind oder ob defensive Kopien beziehungsweise ein anderer Datenvertrag nötig sind.
    
- **VSync-Verhalten dokumentieren:** Die Auswahl von Mailbox, Immediate und FIFO sowie das jeweilige Fallback-Verhalten nachvollziehbar halten.
    

## 🔵 Priorität 4 — Architektur & Diagnose

- **Invalidierungs-Interface überprüfen:** Entscheiden, ob ein backend-neutraler Vertrag außerhalb des Vulkan-spezifischen Namespaces sinnvoller ist.
    
- **Diagnosemethoden vereinheitlichen:** Zusätzliche Trigger-Informationen bewusst in den öffentlichen oder internen Vertrag aufnehmen.
    
- **Swapchain-Manager als Orchestrator erhalten:** Ressourcenaufbau und Ressourcenbesitz bei `VulkanSwapchain` belassen; der Manager koordiniert den Ablauf.
    
- **Diagnose-Logging konfigurierbar machen:** Umfangreiche GC-, Zeit- und Thread-Messungen bei Bedarf aktivieren können.
    
- **Recreation-TODOs koordinieren:** Depth-Ressourcen, Pipeline-Viewport/Scissor, Command Buffers und Frames-in-Flight-Synchronisation gemeinsam mit Renderer und Ressourcenlebenszyklen planen.
    
- **Diagnosefelder bereinigen:** Prüfen, ob alle Sequenznummern und Zeitstempel tatsächlich benötigt werden und korrekt ausgewertet werden.
- 
## `VulkanSwapchainManager` — kritische Befunde

1. Recreation kann den aktiven Zustand verlieren

`RecreateSwapchain()` zerstört die Framebuffer, den Render Pass und die Image Views der alten Swapchain, bevor die neue Swapchain erstellt wird. Scheitert `QueryBuildInfo()` oder `CreateSwapchain()`, bleibt `swapchain` unter Umständen auf einem alten, aber bereits teilweise zerstörten Objekt stehen.

Dazu kommt `OldSwapchain`: Sobald `vkCreateSwapchainKHR` mit dieser alten Swapchain erfolgreich war, kann die alte Swapchain nicht mehr für neue Acquire-Aufrufe verwendet werden. Ein späterer Fehler beim Erstellen abhängiger Ressourcen lässt sich also nicht einfach durch Rückkehr zum alten Objekt beheben.

TODO: Einen expliziten Fehlerzustand und einen kontrollierten Wiederherstellungspfad für fehlgeschlagene Recreation definieren.

2. Dirty-Flag wird zu früh zurückgesetzt

`EnsureSwapchain()` verwendet `Interlocked.Exchange(ref swapchainDirty, 0)`, bevor `RecreateSwapchain()` ausgeführt wird. Wenn während der Recreation ein weiterer Resize eintrifft, kann dieser ein neues Dirty-Flag setzen. Das ist zunächst gut; die Dimensionsübergabe ist aber nicht atomar mit dem Flag verbunden.

`pendingWidth`, `pendingHeight`, `IsMinimized` und `lastInvalidationTrigger` werden ohne gemeinsame Synchronisation gelesen und geschrieben. Die atomare Flag-Operation macht diese Felder nicht automatisch threadsicher.

3. `DeviceWaitIdle`-Ergebnis wird ignoriert

Sowohl bei der Recreation als auch bei `Dispose()` wird `vkApi.DeviceWaitIdle(vkDevice)` aufgerufen, ohne das Resultat zu prüfen. Scheitert der Aufruf, darf der Code nicht einfach davon ausgehen, dass sämtliche GPU-Nutzung beendet ist und alle Ressourcen sicher zerstört werden können.

4. Minimierung und Recreation brauchen einen eindeutigen Vertrag

Bei einer Größe von `0 × 0` setzt der Handler `IsMinimized = true` und kehrt zurück. Das ist sinnvoll. Beim Wiederherstellen wird `IsMinimized = false` gesetzt und das Dirty-Flag markiert. `EnsureSwapchain()` überspringt aber nur anhand von `IsMinimized`; ein bereits ungültiger Swapchain-Zustand oder ein fehlgeschlagener vorheriger Build wird nicht gesondert behandelt.

## Weitere wichtige Befunde

### Surface-Abfragen und `SwapchainBuildInfo`

- `QueryBuildInfo()` prüft die Resultate von `GetPhysicalDeviceSurfaceCapabilities()`, aber nicht die Resultate beider Surface-Format-Abfragen und beider Present-Mode-Abfragen. Fehler oder geänderte Anzahlen können dadurch falsch verarbeitet werden.
    
- Nach dem zweiten Abruf sollte die tatsächlich gelieferte Anzahl berücksichtigt werden; ein `Incomplete`-Ergebnis muss entsprechend behandelt werden.
    
- `SwapchainBuildInfo` ist ein `readonly struct`, aber `Formats` und `PresentModes` sind veränderbare Arrays. Die Struktur ist damit nicht vollständig unveränderlich. Das ist nur relevant, wenn diese Daten tatsächlich außerhalb des kontrollierten Build-Ablaufs verändert werden können.
    
- Die API-Extension-Wrapper werden über `TryGetDeviceExtension` und `TryGetInstanceExtension` geladen. Das allein sollte nicht als Beweis dafür gelten, dass die jeweiligen Extensions beim Erstellen von Device und Instance aktiviert wurden. Diese Aktivierung muss bereits in der entsprechenden Initialisierung sichergestellt sein.
    

### Diagnose und Zeitmessung

- `lastInvalidationTrigger` wird nebenläufig geschrieben und gelesen. Eine einfache `string`-Zuweisung ist zwar atomar, aber nicht gemeinsam mit den zugehörigen Dimensionen und Sequenznummern konsistent.
    
- `lastRecreationEndTimestamp` wird ohne Synchronisation gelesen und geschrieben. Das ist für Diagnosewerte weniger kritisch als der Ressourcenlebenszyklus, sollte aber bei Bedarf konsistent gemacht werden.
    
- `Stopwatch`, `GC.GetTotalMemory`, `GC.GetTotalAllocatedBytes` und Thread-Informationen sind für die Diagnose nützlich. Die ausführliche Protokollierung sollte später jedoch abschaltbar oder konfigurierbar sein, damit sie nicht dauerhaft den normalen Frame-Ablauf belastet.
    

## `IVulkanSwapchainInvalidationHandler` — Architekturgrenze

Die Idee des Interfaces ist gut: Die Fensterverwaltung soll nicht selbst Vulkan-Ressourcen erstellen oder zerstören. Eine kleine, aber wichtige Unstimmigkeit gibt es dennoch:

- Der Vertrag beschreibt sich als backend-neutral, heißt aber `IVulkanSwapchainInvalidationHandler` und liegt in einem Vulkan-spezifischen Namespace.
    
- Falls die Fensterverwaltung dieses Interface direkt referenziert, kennt sie damit zumindest den Vulkan-Backend-Namen.
    
- `OnSwapchainInvalidated(width, height, triggerSource)` ist eine zusätzliche öffentliche Implementierungsmethode, die im Interface selbst nicht enthalten ist. Das ist nicht automatisch falsch, aber der erweiterte Diagnosevertrag sollte bewusst gestaltet werden.
    

Empfehlung: Nicht sofort umbauen. Prüfe beim späteren Architektur-Refactoring, ob dieses Interface zur Vulkan-Integration gehört oder ob ein allgemeiner, backend-neutraler Resize-/Surface-Invalidation-Vertrag besser passt.

---

# 🌋 Vulkan Graphics Integration – Code Refining TODOs

## Priorität 1 – Konstruktoren und Ressourcen-Lifecycle

- Konstruktoren auf teilweise erfolgreiche Initialisierung prüfen und bereits erzeugte native Ressourcen bei Fehlern zuverlässig zurückrollen.
    
- Fehlerpfade bei der Erstellung von `VulkanPresenter` prüfen: Bereits erzeugten `SwapchainManager` freigeben, falls `VulkanSynchronization` nicht initialisiert werden kann.
    
- Fehlerpfade bei `VulkanGraphicsDevice` prüfen: Command Pool freigeben, falls die nachfolgende Command-Buffer-Erstellung fehlschlägt.
    
- Einheitliches Verhalten für wiederholtes `Dispose()` und Nutzung nach `Dispose()` festlegen.
    
- Ownership des übergebenen `VulkanPhysicalLogicalDevice` klären: `VulkanGraphicsDevice` besitzt und entsorgt das Device oder verwendet es lediglich als Abhängigkeit.
    
- Sicherstellen, dass keine GPU- oder Presentation-Operationen auf Ressourcen zugreifen, während diese entsorgt werden.
    

## Priorität 2 – Abhängigkeiten und Disposal-Reihenfolge

- Abhängigkeitsgraph für `VulkanGraphicsDevice`, `VulkanPresenter`, `VulkanSynchronization`, `VulkanSwapchainManager`, `VulkanSurfaceResource` und das native Device dokumentieren.
    
- Zerstörungsreihenfolge anhand tatsächlicher Referenzen und GPU-Nutzung überprüfen.
    
- Sicherstellen, dass Swapchain- und Presentation-Ressourcen vor der Surface und die Surface vor der Instance zerstört werden.
    
- Sicherstellen, dass Command Buffer und Command Pool vor dem Logical Device zerstört werden.
    
- Ownership von gemeinsam verwendeten Vulkan-Objekten und Dispatch-Wrappern eindeutig festlegen.
    

## Priorität 3 – Presenter-Vertrag

- Verhalten von `Present()` und `Resize()` nach `Dispose()` festlegen.
    
- Lebensdauer, Registrierung und Fehlerverhalten von `submissionHandler` definieren.
    
- Render-Thread-Vertrag für `Present()`, `Resize()` und Swapchain-Recreation festlegen und durchsetzen.
    
- Bedeutung von `Extent` definieren: angeforderte Fenstergröße oder tatsächlich nutzbarer Swapchain-Extent.
    
- Zustand bei fehlender, minimierter oder fehlgeschlagen neu erstellter Swapchain eindeutig behandeln.
    
- Voraussetzung für die konkrete Umwandlung von `GraphicsSurface` in `VulkanSurfaceResource` absichern oder strukturell ausdrücken.
    

## Priorität 4 – Device-Vertrag und Capabilities

- Verhindern, dass nach Device-Disposal neue Ressourcen oder Command Encoder erstellt werden.
    
- Sicherstellen, dass Ressourcen zum richtigen Vulkan-Device gehören und dessen Lebensdauer nicht überschreiten.
    
- Bedeutung von `SupportsResourceBinding` prüfen und mit der tatsächlich verfügbaren backendneutralen API abgleichen.
    
- Prüfen, ob `GraphicsAdapter` reale Informationen des ausgewählten physischen Vulkan-Geräts bereitstellen soll.
    
- Ownership und Zuständigkeit für die vom Device gehaltenen Command-Objekte mit Renderer und Command-System abgleichen.
    

## Bereits durch bestehende TODOs abgedeckt – nicht doppelt anlegen

- Swapchain-Recreation, Minimierung und fehlgeschlagene Neuerstellung: bestehende Swapchain-Manager-TODOs ergänzen.
    
- Semaphore-, Fence- und GPU-Lifetime: bestehende Synchronisations-TODOs ergänzen.
    
- Command-Buffer-Recording, Frame-Zustand und Wiederverwendung: bestehende Command-System-/Renderer-TODOs ergänzen.
## `VulkanSurfaceResource`

Die Klasse ist erfreulich schlank: Sie bildet `GraphicsSurface` auf `VulkanSurface` ab und hält die `PresentationDescription`. Einige Lifecycle-Fragen bleiben aber offen.

### Auffälligkeiten

- Konstruktorvalidierung: `description` und `logger` werden nicht hier geprüft. Ob `vkApi`, `instance` und `description.NativeHandle` valide sind, hängt damit von der nachgelagerten `VulkanSurface` ab. Eine durchgängige Validierungsstrategie wäre sinnvoll.
    
- Fehlerhafte Initialisierung: Falls der Konstruktor von `VulkanSurface` nach teilweiser nativer Initialisierung fehlschlägt, muss `VulkanSurface` selbst für Rollback sorgen. `VulkanSurfaceResource` kann das unfertige Objekt nicht zuverlässig entsorgen.
    
- Doppelte Disposal-Aufrufe: `Dispose()` delegiert unmittelbar. Ob wiederholtes Aufrufen sicher ist, hängt von `VulkanSurface.Dispose()` ab. Das sollte über den gesamten Resource-Lifecycle einheitlich geregelt sein.
    
- Abhängigkeiten: Die Surface muss vor ihrer `Instance` entsorgt werden, aber erst nachdem abhängige Swapchain- und Presentation-Ressourcen nicht mehr auf sie zugreifen.
    
- Description und tatsächlicher Zustand: `Description` behält die ursprüngliche `InitialExtent`. Nach einem Resize kann diese vom aktuellen Swapchain-Extent abweichen. Das ist nicht zwingend falsch: Die Description kann bewusst unveränderliche Erstellungsdaten enthalten. Die aktuelle Größe sollte dann über den Presenter beziehungsweise die Swapchain abgefragt werden.
    

Bewertung: Keine große Umstrukturierung erforderlich. Wichtig sind konsistente Lebensdauerregeln und eine klare Unterscheidung zwischen initialer Beschreibung und aktuellem Presentation-Zustand.

## `VulkanPresenter`

Hier liegen die wichtigsten Befunde dieser Kategorie.

### A. Konstruktor: teilweise initialisierte Objekte

Im Konstruktor werden zuerst `SwapchainManager` und danach `Synchronization` erzeugt. Wenn die Synchronisationsinitialisierung fehlschlägt, existiert der Manager möglicherweise bereits mit nativen Ressourcen, ohne dass der Konstruktor ein fertiges `VulkanPresenter`-Objekt zurückgibt.

Das ist besonders relevant, weil der Konstruktor die Verantwortung für den Rollback der bereits erzeugten Komponente übernehmen muss – oder eine klar definierte übergeordnete Factory diese Verantwortung übernimmt.

Außerdem werden die Abhängigkeiten nicht vor der ersten nativen Erstellung validiert: `graphicsDevice`, `surface`, `graphicsConfig`, `logger` und `vkApi`. Die darunterliegenden Klassen sollten weiterhin ihre eigenen notwendigen Voraussetzungen prüfen.

### B. Disposal-Reihenfolge

Aktuell:

1. `Synchronization.Dispose()`
    
2. `SwapchainManager.Dispose()`
    
3. `Surface.Dispose()`
    
4. `submissionHandler = null`
    

Die grundsätzliche Reihenfolge ist nicht automatisch falsch. Entscheidend ist aber, ob der `SwapchainManager` bei seiner Entsorgung noch Synchronisationsobjekte oder den Presenter benötigt. Ebenso müssen ausstehende GPU- und Presentation-Operationen beendet sein, bevor die zugehörigen Objekte zerstört werden.

TODO: Die Abhängigkeits- und Zerstörungsreihenfolge zwischen Presenter, Synchronisation, Swapchain, Surface und Device ausdrücklich festlegen. Nicht blind umsortieren, sondern die tatsächlichen Referenzen und Nutzungspfade prüfen.

### C. `Dispose()` und Wiederverwendung

Es gibt kein lokales `isDisposed`-Flag. Nach `Dispose()` könnten `Present()`, `Resize()` oder die Queue-Properties weiterhin auf bereits freigegebene Objekte zugreifen. Auch das Leeren von `submissionHandler` verhindert nicht, dass ein späterer `Present()`-Aufruf erneut in die Fehlerbehandlung läuft.

Das sollte mit dem Lifecycle-Vertrag der anderen Vulkan-Komponenten abgestimmt werden: entweder zuverlässig idempotentes `Dispose()` mit Schutz gegen weitere Nutzung oder ein klar definierter gemeinsamer Lifecycle-Mechanismus.

### D. Submission-Handler

Die Registrierung ist bereits sinnvoll begrenzt: `AttachSubmissionHandler()` akzeptiert keinen `null`-Handler und verhindert eine zweite Registrierung.

Noch offen sind jedoch die Vertragsdetails:

- Darf der Handler während einer laufenden Submission ersetzt oder gelöst werden?
    
- Was passiert, wenn der Handler eine Exception auslöst?
    
- Ist `Present()` ausschließlich auf dem Render-Thread erlaubt?
    
- Wer garantiert, dass der Handler vor dem Disposal keine weitere Submission erhält?
    

Die Klasse sollte hier keinen zweiten Submission-Lifecycle erfinden, sondern den bestehenden Vertrag zwischen Renderer und Presenter eindeutig durchsetzen.

### E. `Extent`

```
public override GraphicsExtent2D Extent
    => SwapchainManager.Swapchain is null
        ? ((VulkanSurfaceResource)Surface).Description.InitialExtent
        : new GraphicsExtent2D(
            SwapchainManager.Swapchain.Extent.Width,
            SwapchainManager.Swapchain.Extent.Height);
```

Das Verhalten ist als Fallback nachvollziehbar. Zwei Dinge sind aber zu beachten:

- Die konkrete Typumwandlung setzt voraus, dass `Surface` tatsächlich ein `VulkanSurfaceResource` ist. Das trifft im gezeigten Konstruktor zu, weil genau dieses konkrete Objekt übergeben wird – die allgemeine `GraphicsSurface`-Property drückt diese Voraussetzung jedoch nicht aus.
    
- Eine fehlende Swapchain kann mehr bedeuten als „noch nicht erstellt“: beispielsweise minimiertes Fenster oder fehlgeschlagene Neuerstellung. Die initiale Größe ist dann nicht unbedingt die tatsächlich nutzbare Rendergröße.
    

Das ist ein Vertragsthema mit dem `SwapchainManager`: Es sollte klar sein, ob `Extent` die angeforderte Fenstergröße oder den tatsächlich renderbaren Swapchain-Extent repräsentiert.

### F. Resize

`Resize()` delegiert die Invalidierung mit dem Trigger `"WindowResize"` an den Manager. Das ist eine gute Trennung der Zuständigkeiten. Die bereits notierten TODOs zu Thread-Sicherheit, Minimierung, atomarer Zustandsübernahme und fehlgeschlagener Swapchain-Erstellung gelten hier weiterhin.

## `VulkanGraphicsDevice`

Diese Klasse bildet das Vulkan-Gerät auf `GraphicsDevice` ab und stellt Ressourcen- sowie Command-Erstellung bereit. Die Aufteilung ist grundsätzlich verständlich, aber es gibt ein paar wichtige Punkte.

### A. Konstruktor: Ressourcen-Rollback

Die Initialisierung erfolgt schrittweise:

1. `VulkanCommandPool`
    
2. `VulkanCommandBuffer`
    
3. `VulkanCommandRecorder`
    
4. `Adapter` und `Capabilities`
    

Wenn die Erzeugung des Command Buffers scheitert, bleibt der zuvor erstellte Command Pool möglicherweise bestehen. Auch bei späteren Fehlern muss geklärt sein, wer bereits erstellte Ressourcen zurückrollt.

Das ist derselbe übergreifende Fehlerfall wie beim Presenter: Native Ressourcen dürfen nicht allein deshalb verloren gehen, weil ein Konstruktor nicht erfolgreich abgeschlossen wurde.

### B. Disposal und Device-Ownership

Aktuell:

```
public override void Dispose()
{
    CommandBuffer.Dispose();
    CommandPool.Dispose();
    NativeDevice.Dispose();
}
```

Die Reihenfolge Command Buffer → Command Pool → Logical Device ist grundsätzlich sinnvoll und passt zur Abhängigkeit des Buffers von seinem Pool.

Offen bleiben jedoch drei Punkte:

- GPU-Nutzung: Vor der Zerstörung muss sichergestellt sein, dass keine laufenden GPU-Befehle mehr auf diese Ressourcen zugreifen.
    
- Idempotenz: Wiederholtes `Dispose()` wird in dieser Klasse nicht explizit behandelt.
    
- Ownership von `NativeDevice`: `VulkanGraphicsDevice` entsorgt das übergebene `VulkanPhysicalLogicalDevice`. Damit übernimmt es faktisch dessen Ownership. Es muss klar sein, dass kein anderer Besitzer dieselbe Instanz unabhängig entsorgt.
    

Die letzte Frage ist besonders wichtig: Ein injiziertes Objekt ist nicht automatisch ein Objekt, dessen Lebensdauer der Empfänger kontrollieren sollte. Hier ist eine ausdrückliche Ownership-Regel sinnvoll.

### C. Ressourcen-Erstellung

`CreateBuffer()`, `CreateImage()`, `CreateImageView()` und `CreateSampler()` delegieren direkt an die konkreten Vulkan-Ressourcen. Das ist für eine Backend-Implementierung nachvollziehbar.

Dabei gibt es aber ein paar zu prüfende Verträge:

- Gerätezugehörigkeit: Eine Image View darf beispielsweise nicht versehentlich eine Image-Ressource eines anderen Devices verwenden. Die bereits erfassten Ressourcen-TODOs zu Typ-, Geräte- und Lebensdauerprüfungen bleiben relevant.
    
- Fehlerdiagnose: Die Methoden reichen den Logger nicht überall direkt weiter. Das ist nicht zwingend falsch, wenn die Ressourcen ihn nicht benötigen oder ihn über andere Wege erhalten. Die Konstruktoren sollten aber konsistent mit ihren Abhängigkeiten umgehen.
    
- Lebensdauer nach Device-Disposal: Es sollte verhindert werden, dass nach der Freigabe des Devices weitere Ressourcen erzeugt oder bestehende Ressourcen noch verwendet werden.
    

Ich würde hier noch keine zusätzliche Factory-Schicht einführen. Zuerst sollte der bestehende Erstellungsvertrag stabil und einheitlich werden.

### D. Graphics Capabilities

```
Capabilities = new GraphicsCapabilities
{
    SupportsGraphics        = true,
    SupportsPresentation    = true,
    SupportsResourceBinding = false,
    SupportsPipelines       = true,
    SupportsCommandEncoding = true
};
```

`SupportsResourceBinding = false` fällt auf, da der Vulkan-Code bereits einen Descriptor Manager und Descriptor Sets verwendet. Das muss nicht zwangsläufig falsch sein: Möglicherweise bedeutet das Flag, dass die öffentliche, backendneutrale Resource-Binding-Abstraktion noch nicht unterstützt wird.

Die Bedeutung der Capability sollte deshalb geprüft werden, bevor der Wert geändert wird. Ein Flag sollte die tatsächlich nutzbare Funktionalität des Graphics-Backends beschreiben – nicht einfach, ob intern irgendeine ähnliche Vulkan-Funktion existiert.

`Adapter = new GraphicsAdapter("Vulkan Adapter")` ist momentan außerdem nur ein generischer Name. Da das physische Gerät bereits bekannt ist, wäre später zu prüfen, ob Adaptername und weitere Informationen aus den tatsächlichen GPU-Eigenschaften übernommen werden sollen. Das ist ein Qualitätsverbesserungspunkt, kein akuter Architekturfehler.

### E. Command-Erstellung und zentrale Nutzung

`CreateCommandEncoder()` erstellt einen `RecordingGraphicsCommandEncoder`. Gleichzeitig hält das Device selbst einen `CommandPool`, einen `CommandBuffer` und einen `CommandRecorder`.

Das muss kein Widerspruch sein: Der Encoder kann eine backendneutrale Submission aufnehmen, während der Vulkan-Renderer sie in native Befehle übersetzt. Der Vertrag zwischen beiden Pfaden sollte aber eindeutig sein.

Zu prüfen ist insbesondere:

- Welche Komponente besitzt und verwaltet die nativen Command Buffers?
    
- Ist der im Device gespeicherte Command Buffer für alle Frames gedacht oder nur für einen bestimmten Pfad?
    
- Wie werden Frame-Zustand, Recording und Wiederverwendung mit dem zentralen Command-System synchronisiert?
    

Diese Punkte überschneiden sich mit deinen bereits notierten TODOs zum Command-System und Renderer. Ich würde dafür keine zweite, separate TODO-Liste anlegen, sondern die neuen Beobachtungen dort ergänzen.

---

# 🌋 Vulkan Runtime Context & Backend – Code Refining TODOs

## Priorität 1 – Konstruktor-Rollback

- Fehlerbehandlung für die schrittweise Erstellung des gesamten Vulkan-Runtime-Graphs implementieren.
    
- Bei einem Fehler alle bereits erfolgreich erstellten Komponenten in sicherer Reihenfolge freigeben.
    
- Sicherstellen, dass native Ressourcen auch dann bereinigt werden, wenn ein Konstruktor nicht erfolgreich abgeschlossen wird.
    
- Ownership der lokal erstellten Surface und des nativen Devices eindeutig den übergeordneten Komponenten zuordnen.
    
- XML-Dokumentation an die tatsächliche Initialisierungs- und Ownership-Struktur anpassen.
    

## Priorität 1 – Swapchain, RenderPass & Pipeline-Lebensdauer

- Veraltete RenderPass-Referenzen nach Swapchain-Recreation verhindern.
    
- Pipeline-Lebensdauer an den RenderPass und die zugehörige Swapchain-Konfiguration koppeln.
    
- Bei einem RenderPass-Wechsel inkompatible Pipelines kontrolliert verwerfen und neu erstellen.
    
- Sicherstellen, dass alte Pipelines erst nach Abschluss ihrer GPU-Nutzung freigegeben werden.
    
- Renderer und Swapchain-Manager auf einen konsistenten Vertrag für RenderPass-Änderungen abstimmen.
    

## Priorität 1 – Descriptor-Lifecycle

- `ReleaseDescriptorResources()` mit der Descriptor-Manager-Referenz des Renderers abstimmen.
    
- Verwendung eines bereits entsorgten Descriptor Managers durch spätere Submissions verhindern.
    
- Entscheiden, ob Descriptor-Ressourcen nur beim vollständigen Shutdown oder auch während des laufenden Betriebs freigegeben werden dürfen.
    
- Falls Reinitialisierung unterstützt werden soll, einen vollständigen Release-/Recreate-Pfad für Context, Renderer und Descriptor-Ressourcen definieren.
    
- Descriptor Sets, Descriptor Pools, Layouts und referenzierte Ressourcen gemäß ihren tatsächlichen Abhängigkeiten freigeben.
    

## Priorität 1 – Sicheres Disposal

- `Dispose()` gegen Fehler beim Warten auf die GPU und beim Freigeben einzelner Komponenten absichern.
    
- Verhindern, dass ein früh gesetztes Disposal-Flag nach einem fehlgeschlagenen Cleanup alle weiteren Versuche blockiert.
    
- Fehler beim Cleanup protokollieren und die weitere sichere Bereinigung soweit möglich fortsetzen.
    
- Prüfen, ob `VulkanRenderer` eigene Ressourcen besitzt und explizit entsorgt werden muss.
    
- Die dokumentierte Reverse-Order-Regel mit der tatsächlichen Ressourcen-Ownership abgleichen.
    
- Nutzung des Contexts nach Beginn oder Abschluss des Shutdowns eindeutig regeln.
    

## Priorität 2 – Pipeline- und Shader-Cache

- String-Vergleiche für Shader-Namen und Shader-Pfade vereinheitlichen.
    
- Gleichheitsregeln für `GraphicsVertexLayout` als Bestandteil von `PipelineKey` prüfen.
    
- Pfadnormalisierung beziehungsweise Cache-Schlüsselregeln festlegen, um unbeabsichtigte Doppeleinträge zu vermeiden.
    
- Sicherstellen, dass eine neu erstellte Pipeline bei fehlgeschlagener Cache-Übernahme entsorgt wird.
    
- Thread-Sicherheitsvertrag für Pipeline-Erstellung und Cache-Zugriffe definieren.
    
- Bereits bestehende Shader-Binaries nur dann wiederverwenden, wenn die Identitätsregeln eindeutig erfüllt sind.
    

## Priorität 2 – Backend-Lifecycle

- Mehrfache `Initialize()`-Aufrufe erkennen und entweder ablehnen oder kontrolliert behandeln.
    
- Festlegen, ob `SubmitShaders()` und `AttachShaderResolver()` ausschließlich vor der Initialisierung erlaubt sind.
    
- Verhalten von `BindFrameCompletionHandler()` vor der Initialisierung definieren.
    
- Verhalten nach `Shutdown()` festlegen, insbesondere ob eine erneute Initialisierung erlaubt ist.
    
- Sicherstellen, dass Fehler bei `Shutdown()` nicht unbemerkt zu verlorenen Ressourcenreferenzen führen.
    
- Resize-Diagnostik konfigurierbar machen und unnötige Log-Ausgaben im Normalbetrieb vermeiden.
    

## Priorität 3 – Verträge und Dokumentation

- Voraussetzungen und Zuständigkeiten von `VulkanContext`, `VulkanBackend`, `VulkanPresenter` und `VulkanGraphicsDevice` dokumentieren.
    
- Unterschied zwischen Backend-Konfiguration und bereits initialisiertem Runtime-Zustand verdeutlichen.
    
- Fehlerverhalten und Lebensdauer von Frame-Completion-Handlern dokumentieren.
    
- XML-Dokumentation auf veraltete Parameternamen und Beschreibungen prüfen.
## `VulkanContext` – Runtime Composition Root

Die Aufgabe der Klasse ist sinnvoll: Sie baut den Vulkan-Runtime-Graphen auf und stellt dem Backend eine überschaubare API zur Verfügung. Allerdings gibt es einige Lifecycle-Probleme, die wichtiger sind als die reine Codeorganisation.

### A. Kritisch: Konstruktor ohne Rollback

Der Konstruktor erstellt nacheinander zahlreiche native Ressourcen:

- `VulkanDeviceContext`
    
- `VulkanSurfaceResource`
    
- `VulkanPhysicalLogicalDevice`
    
- `VulkanGraphicsDevice`
    
- `VulkanPresenter`
    
- Shader-Binaries und Descriptor Manager
    
- Pipeline-Dictionary und Renderer
    

Wenn beispielsweise `VulkanPresenter` erfolgreich erstellt wurde, aber die Initialisierung des Descriptor Managers oder des Renderers fehlschlägt, wird kein vollständiger `VulkanContext` zurückgegeben. Sein `Dispose()` kann dann nicht aufgerufen werden – und die bereits erstellten Komponenten können verloren gehen.

Das ist ein übergreifender Fehlerpfad, der auch die zuvor besprochenen Konstruktorprobleme der einzelnen Klassen betrifft.

TODO: Die gesamte Runtime-Initialisierung muss bei einem Fehler alle bis dahin erfolgreich erstellten Komponenten zuverlässig zurückrollen. Dabei darf nur entsorgt werden, was tatsächlich initialisiert wurde, und die native Abhängigkeitsreihenfolge muss erhalten bleiben.

### B. Die tatsächliche Initialisierungsreihenfolge weicht von der Dokumentation ab

Die XML-Dokumentation beschreibt eine feste Reihenfolge, in der unter anderem der `SwapchainManager`, Command-Pool, Command-Buffer und Synchronisationsobjekte einzeln erstellt werden.

Der tatsächliche Code delegiert jedoch einen Teil dieser Arbeit:

- `VulkanPresenter` erstellt `VulkanSwapchainManager` und `VulkanSynchronization`.
    
- `VulkanGraphicsDevice` erstellt Command-Pool, Command-Buffer und Recorder.
    
- `VulkanContext` erstellt anschließend Shader, Descriptor Manager und Renderer.
    

Das ist kein unmittelbarer Fehler. Die Dokumentation suggeriert aber, dass `VulkanContext` jedes Subsystem direkt kontrolliert. Tatsächlich gibt es verschachtelte Kompositionsverantwortung.

TODO: Die XML-Dokumentation an die tatsächliche Ownership und Initialisierungsstruktur anpassen. Wichtig ist insbesondere, welche Komponente ein Subsystem erzeugt und welche Komponente es wieder entsorgt.

### C. Kritisch: `initialRenderPass` wird einmalig erfasst

```
presenter.SwapchainManager.EnsureSwapchain();

RenderPass initialRenderPass;

if (presenter.SwapchainManager.Swapchain?.RenderPass?.Handle != null)
    initialRenderPass = presenter.SwapchainManager.Swapchain.RenderPass.Handle;
```

Dieser Render-Pass wird später über die Pipeline-Resolver-Lambda an `GetOrCreatePipeline()` weitergereicht.

Das Problem: Bei einer Swapchain-Neuerstellung kann ein neuer Render-Pass entstehen. Bereits vorhandene Graphics Pipelines sind jedoch an den Render-Pass gebunden, mit dem sie erstellt wurden. Der Renderer erhält hier weiterhin die ursprünglich gespeicherte Referenz.

Wenn der `SwapchainManager` beim Recreation den Render-Pass ersetzt, kann der Context somit einen veralteten Render-Pass für neue Pipelines verwenden.

TODO: Die Lebensdauer von Render-Pass und Graphics Pipelines mit der Swapchain-Recreation koordinieren. Beim Austausch des Render-Passes müssen inkompatible Pipelines rechtzeitig verworfen und mit dem aktuellen Render-Pass neu erstellt werden – oder die Architektur muss sicherstellen, dass der Render-Pass über die Recreation hinweg gültig bleibt.

Das ist ein wichtiger Punkt, weil er mehrere bereits untersuchte Kategorien verbindet: Swapchain, Render-Pass, Graphics Pipeline und Renderer.

### D. Shader-Binaries und Pipeline-Cache

`GetOrCreatePipeline()` übernimmt mehrere Aufgaben: Shader-Auswahl, Auflösung weiterer Shader, Erzeugung temporärer Shader-Binaries und Verwaltung des Pipeline-Caches.

Das funktioniert als erster Ansatz, enthält aber einige wartenswerte Details.

1. Unterschiedliche String-Vergleiche

Bei der Auswahl des Vertex-Artifacts wird der Pfad ohne Beachtung der Groß-/Kleinschreibung verglichen:

```
shaderPath.Equals(
    vkVertexShaderArtifact.Name,
    StringComparison.OrdinalIgnoreCase)
```

Später wird beim Wiederverwenden des bereits vorhandenen Shader-Binaries dagegen `==` verwendet:

```
vertexShader.Name == vkVertexShaderArtifact.Name
```

Dadurch kann die erste Prüfung den vorhandenen Artifact auswählen, die zweite aber trotzdem ein zusätzliches Shader-Binary erzeugen. Das ist nicht zwangsläufig ein Fehler, aber eine unnötige Inkonsistenz.

TODO: Vergleichsregeln für Shader-Namen und -Pfade vereinheitlichen. Außerdem festlegen, ob die Schreibweise Teil der Identität eines Pipeline-Cache-Eintrags sein soll.

2. Pipeline-Cache und Thread-Sicherheit

```
private readonly record struct PipelineKey(
    GraphicsVertexLayout Layout,
    string ShaderPath);
```

Die Cache-Idee ist sinnvoll. Allerdings verwendet der Dictionary-Schlüssel die Gleichheitsregeln von `GraphicsVertexLayout` und `string`. Es sollte geprüft werden, ob `GraphicsVertexLayout` tatsächlich wertbasiert vergleichbar ist und ob unterschiedliche Pfadschreibweisen doppelte Einträge erzeugen können.

Zusätzlich ist `Dictionary` nicht für parallele Schreibzugriffe ausgelegt. Wenn `GetOrCreatePipeline()` ausschließlich auf dem Render-Thread ausgeführt wird, genügt diese Einschränkung als dokumentierter Vertrag. Andernfalls braucht die Cache-Erstellung Schutz vor konkurrierenden Zugriffen.

3. Fehler beim Cache-Eintrag

Die Pipeline wird vor dem Einfügen in das Dictionary erstellt:

```
vkGraphicsPipelines.Add(key, pipeline);
```

Wenn das Einfügen fehlschlägt – beispielsweise durch konkurrierende Erstellung desselben Eintrags –, wird die bereits erstellte Pipeline nicht automatisch freigegeben.

TODO: Die Ownership der neu erstellten Pipeline bis zur erfolgreichen Cache-Übernahme absichern. Bei einem fehlgeschlagenen Einfügen muss die nicht übernommene Pipeline entsorgt werden.

4. Temporäre Shader-Binaries

Die lokalen `ownedVertexBinary`- und `ownedFragmentBinary`-Objekte werden im `finally`-Block entsorgt. Das ist grundsätzlich gut: Vulkan erlaubt es, Shader-Module nach erfolgreicher Pipeline-Erstellung zu zerstören, sofern sie nicht anderweitig benötigt werden.

Die bereits gespeicherten `vkVertexShader`- und `vkFragmentShader`-Objekte bleiben dagegen im Context erhalten und werden beim Disposal freigegeben.

Hier sehe ich keinen grundsätzlichen Architekturfehler. Wichtig ist, dass die Pipeline-Erstellung bei einem Fehler ihre eigenen teilweise angelegten nativen Objekte zuverlässig aufräumt – das ist bereits in deinen Pipeline-TODOs enthalten.

## `ReleaseDescriptorResources()` – wichtiger Lifecycle-Konflikt

```
public void ReleaseDescriptorResources()
{
    if (descriptorManager is null)
        return;

    device.WaitIdle();
    descriptorManager.Dispose();
    descriptorManager = null;
}
```

Das Problem ist nicht primär das `WaitIdle()`, sondern die Referenz des Renderers.

Bei der Renderer-Erstellung wird der Descriptor Manager als Objekt übergeben:

```
vkRenderer = new VulkanRenderer(
    // ...
    descriptorManager,
    logger
);
```

Der Renderer hält nach dem gezeigten bisherigen Code seine eigene Referenz. Wenn `ReleaseDescriptorResources()` den Manager entsorgt und anschließend nur das Feld im Context auf `null` setzt, ändert das diese Referenz nicht.

Damit kann folgender Zustand entstehen:

1. Der Context entsorgt den Descriptor Manager.
    
2. Das Context-Feld wird auf `null` gesetzt.
    
3. Der Renderer hält weiterhin den bereits entsorgten Manager.
    
4. Eine spätere Submission greift auf diesen Manager zu.
    

Die Methode verhindert also nicht automatisch, dass weiterhin ein entsorgtes Objekt verwendet wird. Auch `GetOrCreatePipeline()` kann danach keine neuen Pipelines mehr erstellen, weil es bei einem `null`-Manager absichtlich abbricht.

TODO: Einen konsistenten Lifecycle für Descriptor-Ressourcen definieren. Entweder bleibt der Manager während der gesamten Renderer-Laufzeit gültig, oder Renderer und Context müssen gemeinsam einen kontrollierten Release-/Reinitialisierungspfad unterstützen. Ein bloßes Setzen des Context-Feldes auf `null` reicht nicht.

Zusätzlich ist zu prüfen, ob der Descriptor Manager nach `WaitIdle()` tatsächlich gefahrlos zerstört werden kann und ob alle zugehörigen Descriptor-Sets, Pools und abhängigen Ressourcen korrekt behandelt werden. Die entsprechenden Ressourcen-TODOs bleiben bestehen.

## `Dispose()` – Reverse Order und Fehlerbehandlung

Die Methode beginnt mit:

```
if (isDisposed) return;
isDisposed = true;

device.WaitIdle();
```

### A. Fehler beim Warten auf die GPU

Wenn `device.WaitIdle()` eine Exception auslöst, wird der gesamte restliche Cleanup übersprungen. Da `isDisposed` bereits `true` ist, führt ein zweiter `Dispose()`-Aufruf sofort zum Return.

Das kann die Runtime in einem Zustand hinterlassen, in dem Ressourcen noch existieren, der Context aber nicht mehr versucht, sie freizugeben.

TODO: Den Disposal-Pfad so gestalten, dass ein Fehler beim Warten oder beim Freigeben einer einzelnen Komponente nicht stillschweigend die gesamte restliche Bereinigung verhindert. Dabei muss berücksichtigt werden, dass Ressourcen bei fehlgeschlagenem GPU-Warten nicht einfach bedenkenlos zerstört werden dürfen.

### B. Fehler während der Freigabe

Auch hier gilt: Schlägt beispielsweise `pipeline.Dispose()` fehl, werden die nachfolgenden Komponenten nicht mehr erreicht. Ein robustes Shutdown-Verfahren sollte Fehler protokollieren und die weitere Bereinigung soweit sicher möglich fortsetzen.

Das ist kein Auftrag, sämtliche Exceptions pauschal zu verschlucken. Die Fehler müssen nachvollziehbar bleiben; entscheidend ist, dass ein einzelner Cleanup-Fehler nicht unbemerkt alle übrigen Freigaben verhindert.

### C. Reverse Construction Order

Die Dokumentation verlangt eine exakte umgekehrte Erstellungsreihenfolge. Der tatsächliche Cleanup ist allerdings nur dann korrekt, wenn er auch die Abhängigkeiten berücksichtigt.

Der Renderer wird nach dem Pipeline-Cache und dem Descriptor Manager erstellt, hat im gezeigten Code aber keinen expliziten Disposal-Aufruf. Ob er selbst native Ressourcen besitzt, lässt sich aus diesem Ausschnitt nicht abschließend feststellen.

TODO: Prüfen, ob `VulkanRenderer` eigene Ressourcen besitzt und entsorgt werden muss. Falls nicht, sollte die Dokumentation klarstellen, dass seine Referenzen vor dem Freigeben der referenzierten Komponenten nicht mehr verwendet werden dürfen.

Die übrige Reihenfolge – Pipelines, Descriptor Manager, Shader-Binaries, Presenter, Graphics Device, Vulkan Device Context – ist grundsätzlich plausibel, sofern die konkreten Komponenten ihre jeweiligen Ownership- und GPU-Lifetime-Verträge einhalten.

## 4. `VulkanBackend` – Lifecycle der öffentlichen Backend-Schnittstelle

Der Backend-Konstruktor ist bewusst schlank: Er speichert Konfiguration und Abhängigkeiten, während `Initialize()` erst die nativen Ressourcen erzeugt. Diese Trennung gefällt mir.

Die wichtigsten offenen Punkte betreffen die Zustände vor und nach der Initialisierung.

### A. `Initialize()` kann mehrfach aufgerufen werden

```
vkCoreContext =
    new VulkanContext(
        logger,
        surface,
        graphicsConfig,
        settings,
        pendingVert,
        pendingFrag,
        shaderResolver
    );
```

Es gibt keine Prüfung, ob bereits ein Context existiert. Wird `Initialize()` ein zweites Mal aufgerufen, wird ein neuer Context zugewiesen und die Referenz auf den bisherigen überschrieben, ohne dass dieser vorher entsorgt wird.

TODO: Einen eindeutigen Backend-Lifecycle festlegen. Eine erneute Initialisierung muss entweder abgelehnt oder über einen kontrollierten Shutdown ermöglicht werden.

### B. Shader und Resolver können nach der Initialisierung geändert werden

`SubmitShaders()` und `AttachShaderResolver()` überschreiben ihre Felder, unabhängig davon, ob `vkCoreContext` bereits erstellt wurde.

Der bestehende Context hat seine Shader-Artifacts und den Resolver aber bereits beim Konstruktoraufruf erhalten. Nachträgliche Änderungen am Backend wirken daher nicht automatisch auf die laufende Runtime.

Das ist kein Problem, wenn diese Methoden ausdrücklich nur vor `Initialize()` erlaubt sind. Der Vertrag sollte aber durchgesetzt werden.

### C. `BindFrameCompletionHandler()` vor `Initialize()`

```
public void BindFrameCompletionHandler(Action<ulong> handler)
{
    ArgumentNullException.ThrowIfNull(handler);
    vkCoreContext?.BindFrameCompletionHandler(handler);
}
```

Wenn die Methode vor der Initialisierung aufgerufen wird, wird der Handler stillschweigend nicht registriert.

Hier solltest du entscheiden, welches Verhalten die Engine-API verspricht:

- Registrierung erst nach erfolgreichem `Initialize()` erlauben und andernfalls eine Exception auslösen.
    
- Oder die Registrierung zwischenspeichern und nach erfolgreicher Initialisierung an den Context weitergeben.
    

Wichtig ist, dass der Handler nicht unbemerkt verloren geht.

### D. `Shutdown()` und `Dispose()`

```
public void Shutdown()
{
    vkCoreContext?.Dispose();
    vkCoreContext = null;
}
```

Die Methode ist bei einem fehlenden Context unproblematisch und setzt die Referenz nach erfolgreichem Disposal zurück. Falls `Dispose()` jedoch eine Exception auslöst, wird die Zuweisung auf `null` nicht erreicht.

Das Verhalten muss mit der robusteren Fehlerbehandlung des Contexts abgestimmt werden. Außerdem sollte geklärt sein, ob nach `Shutdown()` ein erneuter `Initialize()`-Aufruf erlaubt ist.

### E. Diagnose-Logging beim Resize

`Resize()` protokolliert bei jedem Aufruf Zeitstempel, Dimensionen und Thread-Informationen. Für die aktuelle Fehlersuche ist das nützlich. Dauerhaft sollte dieses Diagnose-Logging aber konfigurierbar sein, damit häufige Resize-Ereignisse nicht unnötig Log-Ausgaben erzeugen.

Das passt zu deinen bereits notierten TODOs für konfigurierbare Vulkan-Diagnostik.

---
