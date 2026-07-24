# Early Development / TKingEngine 0.11.0.0 - ++

---

## 0.11.0.0 EDev ✅ | 'Vulkan Renderer Backend — Single-Frame CPU-synchronisiert' - 31.05.2026 – 01.06.2026

Das Vulkan-Rendering-Subsystem wurde vollständig als layerkonformes, backend-unabhängiges System implementiert.
Die Architektur trennt Abstraktion, Komposition und Implementierung strikt: `Root` kennt ausschließlich `IRendererBackend` und `IRendererBackendFactory`, während die gesamte Vulkan-Ressourcenkette ausschließlich in `Infrastructure` lebt.
Der `VulkanDeviceContext` kapselt erstmals `PhysicalDevice`-Auswahl, `LogicalDevice`-Erstellung und Queue-Families als eigenständige Einheit.
Das System arbeitet single-frame-in-flight mit CPU–GPU-Synchronisation über `VkFence`.

> **Für nächste Schritte**
> ⚠️ `VulkanDebugMessenger` und `VulkanInstance` implementieren noch kein `IDisposable`. `VulkanRendererBackend.Dispose()` kann sie daher nicht freigeben.
> In `VulkanRendererBackendFactory` ist die initiale Fenstergröße hardcoded (`1920x1080`). `RendererConfig` ist aktuell ein leeres Record ohne Felder.
> `WindowModule` nutzt `EngineConfig.Graphics` zur Backend-Auswahl. `RendererModule` instanziiert `VulkanRendererBackendFactory` direkt — ohne Rücksicht auf `EngineConfig`.
> `RendererModule` ist aktuell `public` — inkonsistent mit allen anderen Modulen.
> `WindowModule.NativeHandle` wird in `Activate()` gesetzt, weil `Silk.NET.IWindow.Native` erst nach dem `Load`-Event verfügbar ist. `Validate()` prüft `NativeHandle` aktuell nicht (auskommentiert).

### TKingEngine.Abstractions

Verträge für das backend-unabhängige Renderer-System. Kein Vulkan, kein OpenGL — nur Interface-Definitionen.

#### Hinzugefügt:
+ `IRendererBackend` — Lifecycle-Vertrag für Renderer-Backends (`Initialize`, `RenderFrame`, `IDisposable`); einzige Rendering-Schnittstelle für `Modules` und `Root`
+ `IRendererBackendFactory` — Factory-Vertrag zur Konstruktion eines `IRendererBackend` aus `RendererConfig`, `INativeWindowHandle` und `ILogger`; ermöglicht Austausch von Vulkan durch OpenGL ohne Änderung in `Root`
+ `RendererConfig` — backend-unabhängiges Konfigurationsrecord für die Factory; aktuell ohne Felder, vorbereitet für Auflösung, VSync, MSAA
+ `INativeWindowHandle` — plattformunabhängige Fensterschnittstelle mit Win32-, X11-, Wayland- und Cocoa-Handles; entkoppelt `VulkanSurface`-Erstellung von Silk.NET


### TKingEngine.Infrastructure

Vollständige Vulkan-Ressourcenkette sowie Silk.NET-Adapter. Alle Vulkan-Typen bleiben innerhalb dieser Schicht.

#### Hinzugefügt:
+ `VulkanDeviceContext` — kapselt `PhysicalDevice`-Auswahl, `LogicalDevice`-Erstellung, Queue-Family-Auflösung (`GraphicsFamily`, `PresentFamily`) sowie `GraphicsQueue` und `PresentQueue`; ersetzt alle direkten Device-/Queue-Zugriffe in höheren Layern
+ `VulkanRendererBackend` — implementiert `IRendererBackend`; besitzt den vollständigen Vulkan-Ressourcenstack (`VulkanContext`, `VulkanSurface`, `VulkanDeviceContext`, `VulkanCommandPool`, `VulkanSwapchainManager`, `VulkanCommandBuffer`, `VulkanSynchronization`) und gibt ihn in korrekter Reihenfolge in `Dispose()` frei
+ `VulkanRendererBackendFactory` — implementiert `IRendererBackendFactory`; baut den gesamten Vulkan-Stack sequenziell auf (Context → Surface → Device → Swapchain → CommandPool → CommandBuffer → CommandRecorder → Synchronization → Renderer → Backend) und gibt `IRendererBackend` zurück
+ `SilkNetNativeWindowHandle` — adaptiert `Silk.NET.Core.Contexts.INativeWindow` auf `INativeWindowHandle`; einzige Stelle im Codebase mit Lesezugriff auf Silk.NET-Plattformhandles (Win32, X11, Wayland, Cocoa)


### TKingEngine.Root

Kompositions-Root erhält `RendererModule` und `WindowModule` wird um den nativen Handle erweitert.

#### Hinzugefügt:
+ `RendererModule` — kapselt den vollständigen Renderer-Lifecycle (`Wire` → `Validate` → `Activate`); löst `CoreModule` und `WindowModule` auf, erstellt `VulkanRendererBackendFactory`, ruft `factory.Create(...)` mit `INativeWindowHandle` auf und registriert `RenderManager` in `RegisterInitializable`, `RegisterRenderable`, `RegisterDisposable`; kein Vulkan-Typ sichtbar

#### Verändert:
~ `WindowModule` — Property `NativeHandle` (`INativeWindowHandle`) ergänzt; wird in `Activate()` nach dem `window.Load`-Event über `Window.GetNativeHandle()` befüllt, da `Silk.NET.IWindow.Native` erst nach Window-Initialisierung verfügbar ist
~ `EngineOrchestrator` — `RendererModule` in `RegisterModules()` aktiv registriert; Reihenfolge: `CoreModule → WindowModule → InputModule → CursorModule → RendererModule`


### TKingEngine.Modules

#### Verändert:
~ `RendererManager` — vollständig auskommentiert; Implementierung war OpenGL-spezifisch und inkompatibel mit der neuen backend-unabhängigen Architektur; wird in einem separaten Schritt durch `RenderManager` (`TKingEngine.Modules.Graphic.Render`) ersetzt

---

## 0.11.1.0 EDev 🔄 | 'Renderer Backend Decoupling & Layer Architecture Enforcement' - 04.06.2026

Der `RendererModule` wurde vollständig vom Infrastructure-Layer entkoppelt.
Die Verantwortung für Backend-Konstruktion, Native-Handle-Zugriff und Factory-Selektion wurde aus dem ROOT-Layer entfernt und in dedizierte Abstraktionsschichten verschoben.
Die Änderungen bilden die Grundlage für eine spätere einheitliche, bruchfreie Layer-Architektur mit verbindlichen Regeln für alle Schichten.

> **Für nächste Schritte**
> - ⚠️ Eine einheitliche, vollständige Architekturverfassung für die `TKingEngine` ausarbeiten
> - ⚠️ Klare, schriftlich fixierte Layer-Regeln definieren — verbindlich für alle Entwickler und AI-Assistenten
> - ⚠️ Alle bestehenden Layer auf Regelkonformität prüfen und bereinigen
> - ⚠️ Sicherstellen, dass kein Layer seine definierten Abhängigkeitsgrenzen verletzt
> - ⚠️ Architekturbrüche systematisch identifizieren und dokumentieren bevor neue Systeme entstehen


### TKingEngine.Abstractions

Verträge und Interfaces für den Renderer-Backend-Resolver.

#### Hinzugefügt:
+ `IRendererBackendResolver` — zentrales Interface für die Backend-Selektion; reduziert auf eine einzige Methode `Resolve(GraphicsBackendSettings)` um RendererModule vollständig von Konstruktionsdetails zu entkoppeln

#### Verändert:
~ `IRendererBackendResolver` — Signatur von `Resolve(GraphicsBackendSettings, RendererConfig, INativeWindowHandle, IEventBus, ILogger)` auf `Resolve(GraphicsBackendSettings)` vereinfacht; alle Kontextparameter wurden in `RendererContext` ausgelagert


### TKingEngine.Modules

Eigenständige Engine-Systeme ohne Kenntnis über konkrete Backend-Implementierungen.

#### Hinzugefügt:
+ `RendererContext` — kapselt alle deferred Abhängigkeiten (`INativeWindowHandle`, `IEventBus`, `ILogger`, `RendererConfig`) als `Func<T>`-Delegates; ermöglicht Konstruktion vor Window-Erstellung ohne Auswertung
+ `RendererBackendResolver` — einzige erlaubte Naht zwischen `Modules.Graphic` und `Infrastructure`; mappt `GraphicsBackendSettings`-Typen via `switch`-Expression auf konkrete `IRendererBackendFactory`-Implementierungen

#### Verändert:
~ `RenderManager` — Konstruktor zurück auf `(IRendererBackend, ILogger)` reduziert; keine Backend-Auflösung mehr intern; empfängt ausschließlich fertig konstruiertes Backend
~ `RendererBackendResolver` — Konstruktor nimmt `RendererContext` statt einzelner Parameter; `Resolve()`-Methode evaluiert deferred Delegates erst beim Aufruf in der Activate-Phase


### TKingEngine.Root

Registrierung, Orchestrierung und Kompositionswurzel ohne Infrastructure-Referenzen.

#### Verändert:
~ `RendererModule` — vollständig auf reine Orchestrierungsverantwortung reduziert; kein `GetNativeHandle()`-Zugriff, kein `EventBus`-Zugriff für Backend-Konstruktion, kein `RendererConfig`-Aufbau; Activate-Phase ruft ausschließlich `resolver.Resolve(EngineConfig.Graphics)` auf
~ `RendererModule` — Wire-Phase entfernt `WindowModule`-Abhängigkeit; nur noch `CoreModule` wird für `core.Logger` verdrahtet
~ `EngineOrchestrator` — `RegisterModules()` baut `RendererContext` mit deferred Delegates auf und übergibt `IRendererBackendResolver` an `RendererModule`; kein Infrastructure-Typ wird in ROOT mehr referenziert

#### Entfernt:
- `RendererModule` — direkte Instantiierung von `VulkanRendererBackendFactory` entfernt
- `RendererModule` — direkte Referenz auf `TKingEngine.Infrastructure.*` entfernt
- `RendererModule` — `WindowModule`-Verdrahtung für Native-Handle-Zugriff entfernt

---

## 0.11.2.0 EDev ✅ | 'Renderer Dependency Decoupling + Clean Root Orchestration' - 04.06.2026

Die Verantwortung für `RendererBackendResolver` und `RendererContext` wurde aus der Root-Schicht entfernt und in die `Infrastructure`-Schicht verschoben. Dadurch wurde die Abhängigkeit des `RendererModule` von der Root-Orchestrierung eliminiert und die Renderer-Pipeline vollständig in die Module-/Infrastructure-Grenze verlagert.

Der `EngineOrchestrator` wurde bereinigt und enthält keine direkten `Modules`-Abhängigkeiten mehr, sondern arbeitet ausschließlich mit `Core` und `Abstractions`. Die Architektur folgt nun konsequent der Regel, dass Root nur registriert und keine Systemlogik oder Infrastruktur-Entscheidungen mehr trifft.

Der `RendererModule` ist dadurch vollständig unabhängig von der Orchestrator-Logik und kapselt die Erstellung des Render-Backends selbst über die Infrastructure-Seite.

> **Für nächste Schritte**
> - Vulkan Backend Stabilität verbessern (Swapchain / Synchronisation / Resize Handling)
> - Render Pipeline intern strukturieren (Frame Lifecycle Konsistenz)
> - Infrastructure Boundary weiter stabilisieren


### TKingEngine.Root

Die Root-Schicht ist ausschließlich für Orchestrierung und Modulregistrierung zuständig. Keine Module-Interna oder Infrastruktur-Logik ist hier erlaubt.

#### Verändert:
~ `EngineOrchestrator` — Entfernt direkte Modul-/Renderer-Kontext-Erzeugung; beschränkt auf Core/Abstractions-basierte Registrierung
~ `RendererModule` — Entfernt Resolver-/Context-Initialisierung aus Root-Verantwortung; Infrastruktur übernimmt Backend-Auflösung


### TKingEngine.Modules

Die Module-Schicht kapselt Engine-Systeme und bleibt unabhängig von Root-Orchestrierungslogik.

#### Verändert:
~ `RendererModule` — übernimmt vollständige Backend-Auflösung über Infrastructure-Layer, keine Root-Verkabelung mehr notwendig


### TKingEngine.Infrastructure

Infrastructure übernimmt nun explizit die technische Vermittlung zwischen Engine-Verträgen und externen APIs.

#### Hinzugefügt:
+ `RendererBackendResolver` — zentraler Backend-Dispatcher für Vulkan/OpenGL Implementierungen
+ `RendererContext` — gekapselte, lazy evaluierte Provider-Struktur für Window/Event/Config Zugriff

---

## 0.11.2.0 EDev ✅ | 'Engine Frame Lifecycle Foundation' - 04.06.2026

Einführung eines backend-agnostischen Frame-Lifecycle-Systems als Grundlage für die engineweite Frame-Verwaltung.
Der `FrameContext` etabliert eine saubere Datenschicht zwischen Core-Logik und Rendering-Backend, ohne Grafik-API-Konzepte in höhere Schichten zu tragen.
`RenderManager` übernimmt die Ownership des Frame-Zyklus und koordiniert `BeginFrame → RenderFrame → EndFrame` ohne Kenntnis über Vulkan-Interna.

> **Für nächste Schritte**
> - `DeltaTime` in `FrameContext` aus echtem Render-Delta statt Interpolations-Alpha speisen
> - `EngineFrameLifecycle` für Multi-Frame-in-Flight vorbereiten


### TKingEngine.Abstractions

Verträge und gemeinsame Typdefinitionen der Frame-Lifecycle-Schicht. Kein Grafik-API-Bezug.

#### Hinzugefügt:
+ `FrameContext` — immutabler `readonly struct` mit `FrameId` und `DeltaTime`; enthält keine Grafik- oder Plattformtypen
+ `IFrameLifecycle` — Interface mit `BeginFrame(float deltaTime) → FrameContext` und `EndFrame()`; vollständig backend-agnostisch

#### Verändert:
~ `IRendererBackend` — `RenderFrame()` auf `RenderFrame(FrameContext frameContext)` angepasst, um den engine-seitigen Frame-Kontext in das Backend durchzureichen


### TKingEngine.Core

Enthält die Default-Implementierung des Frame-Lifecycle ohne Abhängigkeit zu Grafik-Systemen.

#### Hinzugefügt:
+ `EngineFrameLifecycle` — konkretes `IFrameLifecycle`; verwaltet monoton steigenden `FrameId`-Zähler und produziert `FrameContext` je Frame


### TKingEngine.Infrastructure

Vulkan-Infrastruktur erhält `FrameContext` als Eingangsparameter; Vulkan-interne Synchronisation bleibt unverändert.

#### Hinzugefügt:
+ `VulkanRendererResources` — kapselt Vulkan-Ressourcen zur klareren Trennung von Lebenszyklus-Ownership und Frame-Loop-Logik

#### Verändert:
~ `VulkanRendererBackend` — `RenderFrame(FrameContext)` implementiert; loggt `FrameId`, leitet intern an unverändertes `VulkanRenderer.RenderFrame()` weiter


### TKingEngine.Modules

`RenderManager` wird zum Frame-Besitzer und koordiniert den vollständigen Frame-Zyklus.

#### Verändert:
~ `RenderManager` — `IFrameLifecycle` per Konstruktor injiziert; `Render(double alpha)` führt nun `BeginFrame → RenderFrame(frameContext) → EndFrame` aus


### TKingEngine.Root

Orchestrierung der neuen Frame-Lifecycle-Abhängigkeit im Aktivierungspfad.

#### Verändert:
~ `RendererModule` — erstellt `EngineFrameLifecycle` in `Activate()` und übergibt es an `RenderManager`

---

## 0.11.3.0 EDev 🔄 | 'Vulkan Namespace Restructuring & Dispose Chain Completion (Part 1)' - 05.06.2026

Die bisherigen God-Namespaces im Vulkan-Backend wurden in semantisch klare Unternamespaces aufgeteilt.
Die neue Struktur trennt `Core`, `Command`, `DeviceServices`, `Rendering`, `Resources` und `Swapchain` als eigenständige Verantwortungsbereiche.
Gleichzeitig wurden kritische `IDisposable`-Lücken in der gesamten Vulkan-Shutdown-Kette identifiziert und geschlossen — betroffen waren `VulkanApi`, `VulkanInstance`, `DebugMessenger`, `VulkanDeviceContext` und `VulkanRendererBackend`.


### TKingEngine.Infrastructure

Die `Infrastructure`-Ebene enthält den gesamten Vulkan-Backend-Code inklusive Lifecycle-Verwaltung, Device-Abstraktion und Renderer-Integration.

#### Verändert:
~ `TKingEngine.Infrastructure.Graphics.Vulkan` — God-Namespace aufgelöst; Verantwortungsbereiche in `Core`, `Command`, `DeviceServices`, `Rendering`, `Resources` und `Swapchain` überführt. Das `VK`-Präfix wurde konsequent aus allen Ordner- und Namespacenamen entfernt — der semantische Name des Subsystems wird direkt verwendet
~ `VulkanDeviceContext` — `IDisposable` implementiert; `LogicalDevice` wird nun korrekt über `vkApi.DestroyDevice()` freigegeben. Zuvor fehlte jeglicher Dispose-Pfad

#### Gefixt:
* `VulkanRendererBackend` — `VulkanDeviceContext` (`Context`) wurde bei Shutdown nicht disposed; Lücke in der Teardown-Sequenz geschlossen
* `VulkanApi` — wurde nicht disposed; fehlende Freigabe des Silk.NET API-Entry-Points ergänzt
* `VulkanInstance` — wurde nicht disposed; `VkInstance`-Destruction beim Shutdown fehlte
* `DebugMessenger` — wurde nicht disposed; Validation-Layer-Callback wurde bei Shutdown nicht korrekt abgemeldet und freigegeben

---

## 0.11.4.0 EDev 🔄 | 'Triangle Generation — GPU Vertex Buffer & Scene Assembly (Part 2)' - 06.06.2026

Zweiter Teil der Dreieck-Generierung: Vertex-Daten fließen nun vollständig vom CPU-seitigen `Vertex`-Struct bis in den GPU-Buffer.
`VulkanVertexBuffer` übernimmt die gesamte Vulkan-Buffer-Allokation, Memory-Selektion und den Host-seitigen Upload via `ReadOnlySpan<Vertex>`.
`VulkanMesh` kapselt Buffer und Vertexanzahl als abgeschlossene Render-Einheit.
`VulkanScene` assembliert das erste Dreieck mit hartkodierten Positionsdaten und übergibt es dem Mesh-System.

> **Für nächste Schritte**
> - ⚠️ `VulkanVertexBuffer` nutzt direktes Host-Mapping (kein Staging Buffer) — für größere Geometrie durch Staging ersetzen
> - ⚠️ `VulkanScene` von hartkodierten Vertices auf externe Mesh-Daten umstellen


### TKingEngine.Abstractions

Die `Abstractions`-Ebene definiert GPU-kompatible Vertex-Datenstrukturen sowie die engine-seitigen Mathematiktypen.

#### Verändert:
~ `Vec2D` — Konstruktor `Vec2D(float x, float y)` ergänzt; ermöglicht direkte Initialisierung von Position-Daten in der Vertex-Assemblierung
~ `Vec3D` — Konstruktor `Vec3D(float x, float y, float z)` ergänzt; ermöglicht direkte Initialisierung von Color-Daten im Vertex-Kontext
~ `Vertex` — `Position` als `Vec2D` und `Color` als `Vec3D` typisiert; `GetBindingDescription()` liefert `VertexInputBindingDescription`, `GetAttributeDescriptions()` liefert `VertexInputAttributeDescription[]` mit korrekten Format- und Offset-Angaben für `R32G32Sfloat` und `R32G32B32Sfloat`


### TKingEngine.Infrastructure

Die `Infrastructure`-Ebene implementiert den vollständigen Vulkan-seitigen Buffer-Lifecycle und die Szenen-Assemblierung.

#### Hinzugefügt:
+ `VulkanMesh` — aggregiert `VulkanVertexBuffer` und `VertexCount` als geschlossene Render-Einheit; implementiert `IDisposable` mit kaskadierten Buffer-Dispose
+ `VulkanScene` — assembliert das erste Dreieck: hält 3 Vertices mit `Vec2D`-Position und `Vec3D`-Color, erstellt `VulkanVertexBuffer` und konstruiert daraus `VulkanMesh`

#### Verändert:
~ `VulkanVertexBuffer` — akzeptiert `ReadOnlySpan<Vertex>` als Eingabe; vollständiger Buffer-Lifecycle: `CreateBuffer` → `FindMemoryType` (`HostVisibleBit | HostCoherentBit`) → `AllocateMemory` → `BindBufferMemory` → Map/Upload via `Span<Vertex>.CopyTo` → `UnmapMemory`; `IDisposable` mit Handle-Guard auf `Buffer.Handle` und `Memory.Handle`

---

## 0.11.5.0 EDev ✅ | 'Vulkan Triangle Render Pass' - 07.06.2026

Erstes vollständiges Vulkan-Rendering eines Dreiecks erfolgreich implementiert.
`VulkanShaderModule` und `VulkanScene` wurden als eigenständige Systeme eingeführt und in den Renderer integriert.
Die aktuelle Architektur weist strukturelle Schwächen auf: Vulkan-Ressourcen werden derzeit ohne klare Ownership-Hierarchie verwaltet, was zu einem fehlerhaften Shutdown führt, da nicht alle Objekte geordnet disposed werden.
Ein vollständiger Pipeline-Overhaul ist der definierte nächste Schritt zur Stabilisierung der Vulkan-Architektur.

> **Für nächste Schritte**
> ⚠️ Pipeline-Overhaul: Klare Ownership-Hierarchie für alle Vulkan-Ressourcen definieren
> ⚠️ Geordnete Dispose-Reihenfolge aller Vulkan-Objekte beim Shutdown sicherstellen
> ⚠️ Shader-Erstellung aus dem Renderer herauslösen und in dediziertes Factory-System überführen


### TKingEngine.Module

Die `Module`-Ebene enthält die eigenständigen Vulkan-Rendersysteme, darunter Pipeline- und Scene-Verwaltung.

#### Hinzugefügt:
+ `VulkanShaderModule` — kapselt das Laden und Erstellen von SPIR-V-kompilierten Shader-Modulen zur Übergabe an die `VulkanGraphicsPipeline`
+ `VulkanScene` — verwaltet szenenbezogene Render-Objekte und stellt diese dem Renderer zur Verfügung
+ `triangle.vert` / `triangle.frag` — GLSL-Shader-Quelldateien für das erste Vulkan-Dreieck, kompiliert via Vulkan SDK zu `triangle.vert.spv` / `triangle.frag.spv`

#### Verändert:
~ `VulkanGraphicsPipeline` — angepasst, um `VulkanShaderModule` und `VulkanScene` als Eingaben zu akzeptieren; Shader-Erstellung erfolgt vorerst direkt über die Renderer-Factory
~ `VulkanRenderer` — erweitert um Initialisierung von `VulkanGraphicsPipeline` und `VulkanScene`; Shader-Module werden temporär innerhalb der Factory-Methode des Renderers erzeugt


### TKingEngine.Infrastructure

Die `Infrastructure`-Ebene koordiniert den Aufbau und Shutdown der Vulkan-Laufzeitumgebung.

#### Gefixt:
* `VulkanContext` / Shutdown-Pfad — bekannter Fehler: nicht alle Vulkan-Objekte werden beim Beenden geordnet disposed; Root-Ursache ist fehlende Ownership-Struktur zwischen Pipeline, Scene und ShaderModulen — **Behebung im geplanten Pipeline-Overhaul**

---

## 0.11.5.1 EDev 🔄 | 'Typed LogCategory Logging API (Part 1)' - 07.06.2026

`ConsoleLogger` wurde auf typisierte `LogCategory`-Enum-Parameter umgestellt.
Alle aktiven Layer nutzen nun einheitlich `logger.Info(LogCategory, context, message)`.

> **Für nächste Schritte**
> ⚠️ `TKingEngine.Infrastructure` — verbleibende Logger-Aufrufe auf neue Signatur migrieren


### TKingEngine.Infrastructure

#### Verändert:
~ `ConsoleLogger` — Logging-Signatur auf typisierte `LogCategory`-Enum-Parameter umgestellt


### TKingEngine.Core

#### Verändert:
~ Logger-Aufrufe — auf `LogCategory`-Signatur migriert


### TKingEngine.Module

#### Verändert:
~ Logger-Aufrufe — auf `LogCategory`-Signatur migriert


### TKingEngine.Root

#### Verändert:
~ Logger-Aufrufe — auf `LogCategory`-Signatur migriert


### TKingEngine.Game

#### Verändert:
~ Logger-Aufrufe — auf `LogCategory`-Signatur migriert

## 0.11.5.2 EDev 🔄⚠️ | 'Vulkan Infrastructure Code Quality & Logging Consistency (Part 2)' - 10.06.2026

Umfassende Überarbeitung der Vulkan-Infrastruktur mit Fokus auf Code-Konsistenz, Logging-Hierarchie und Architekturvorbereitung.
Die Logger wurden systematisch überarbeitet, um Trace-Level für Debug-Spam zu verwenden und die Core-Logging-API konsistent anzuwenden.
Namespace-Struktur für `VulkanOrchestrator` wurde vorbereitet, um die Runtime-Koordination zu zentralisieren und `VulkanRenderer` zu entkoppeln.

> **Für nächste Schritte**
> - `VulkanRenderer` refactoring durchführen (kritisch markiert)
> - `Input`-System in Infrastructure migrieren
> - `Window`-System überarbeiten und dokumentieren
> - Offene Bugs in Vulkan-Pipeline beheben


### TKingEngine.Infrastructure

Die `Infrastructure`-Ebene kommuniziert zwischen plattformspezifischen Wrappern und der Engine-Runtime.

#### Hinzugefügt:
+ Namespace-Vorbereitung für `VulkanOrchestrator` — zentralisiert Runtime-Koordination zwischen Vulkan-Subsystemen
+ TODO-Kommentare für architekturkritische Refactoring-Punkte — dokumentiert technische Schulden und zukünftige Änderungen

#### Verändert:
~ Logger-Aufrufe auf `Console.Logger` migriert — vollständige Konsistenz mit dem Core-Logging-System
~ Debug-Spam auf `Trace`-Level verschoben — reduziert unnötige Konsolenausgaben bei normalem Betrieb
~ XML-Summaries aktualisiert — verbesserte Code-Dokumentation für Vulkan-Komponenten
~ `VulkanRenderer` als refactoring-kritisch markiert — aktuelle Architektur verhindert saubere Orchestrierung

#### Gefixt:
* Inkonsistente Logging-Level korrigiert — Debug/Info für wichtige Events, Trace für detaillierte Traces


### TKingEngine.Core

#### Verändert:
~ `Console.Logger`-API als Standard etabliert — konsistente Logging-Schnittstelle für gesamte Engine

---

## 0.11.6.0 EDev ✅ | 'Logger Overhaul & Input System Integration (Part 3 Comnplete)' - 11.06.2026

Logger Overhaul wurde finalisiert und als Teil 3 abgeschlossen.
Input-System wurde auf Silk.NET-Basis implementiert, um plattformübergreifende Eingabeverarbeitung zu ermöglichen.
Mehrere Bugfixes stabilisieren die Runtime weiter.

> **Für nächste Schritte**
> - Vulkan Queue Fehler beheben


### TKingEngine.Root

#### Hinzugefügt:
+ `Logger` System — finale Implementierung des Logging-Systems abgeschlossen

#### Gefixt:
* Diverse Runtime-Bugs — Stabilität verbessert


### TKingEngine.Infrastructure

#### Hinzugefügt:
+ Input System mit `Silk.NET` — plattformübergreifende Eingabeverarbeitung implementiert

---

## 0.11.7.0 EDev ✅ | 'Vulkan Swapchain Stabilization & Dynamic Viewport' - 12.06.2026

Kritische Vulkan-Swapchain-Fehler behoben und dynamische Viewport-Anpassung implementiert.
Die `VulkanSwapchain` wurde stabilisiert, indem fehlerhafte Ressourcen-Lifecycle-Logik korrigiert wurde.
Der `GraphicsPipeline` unterstützt nun `DynamicState` für Viewport und Scissor, die im `CommandRecorder` zur Laufzeit gesetzt werden.
Zusätzlich wurden selbst verursachte `InputModule`-Fehler behoben und der `FixedUpdate`-Throw entfernt.

> **Für nächste Schritte**
> - Swapchain-Recreation-Flow vollständig testen
> - CommandRecorder API weiter abstrahieren
> - TimeManager-Verhalten unter Last prüfen


### TKingEngine.Infrastructure

Die `Infrastructure`-Ebene stellt plattformspezifische Implementierungen für Grafik, Input und Window-Systeme bereit.

#### Gefixt:
* `VulkanSwapchain` — fehlerhafte Ressourcen-Lifecycle-Logik korrigiert, Swapchain-Creation stabilisiert
* `VulkanGraphicsPipeline` — `DynamicState` für `Viewport` und `Scissor` hinzugefügt, um Window-Resize korrekt zu unterstützen
* `VulkanCommandRecorder` — `SetViewport()` und `SetScissor()` Methoden implementiert für dynamische Viewport-Anpassung an Window-Extent


### TKingEngine.Root

Die `Root`-Ebene orchestriert Engine-Module und deren Lifecycle-Integration.

#### Gefixt:
* `InputModule` — selbst verursachte Fehler in der `Wire`-Phase korrigiert, fehlerhafte Dependency-Injection behoben
* `FixedUpdate` — fehlerhaften `throw` entfernt, der fälschlicherweise auf TimeManager-Bug hindeutete


### TKingEngine.Game

Spiel-spezifische Implementierungen außerhalb der Engine.

#### Verändert:
~ `Create your Adventure (CyA)` — Logger in Initialization-Phase integriert für besseres Debugging

---

## 0.11.8.0 EDev ✅ | 'Multi-Frame-in-Flight Synchronization' - 14.06.2026

Implementierung der Multi-Frame-in-Flight Architektur zur Parallelisierung von CPU- und GPU-Arbeit.
Der Vulkan Renderer unterstützt nun drei gleichzeitig verarbeitbare Frames durch erweiterte Synchronisationsprimitive (`Semaphore[]`, `Fence[]`) und framebasierten Command Buffer Zugriff.
Die Modularisierung wurde fortgesetzt: `VkSynchronisationModule` wurde extrahiert, `VkFrameModule` zu `VkRenderModule` umbenannt und `VkResourceModule` zur Kapselung von Scene-Daten eingeführt.

> **Für nächste Schritte**
> - Ownership-Architektur mit `VulkanOrchestrator` implementieren
> - Build → Validate → Activate → Wired Pattern einführen
> - Optimierung und vollständige Dokumentation


### TKingEngine.Infrastructure

Die `Infrastructure`-Ebene kapselt plattformspezifische Runtime-Systeme und Wrapper für externe APIs.

#### Hinzugefügt:
+ `VulkanSynchronization.MaxFramesInFlight` — Konstante für gleichzeitig verarbeitbare Frames (3)
+ `VulkanSynchronization.ImageAvailableSemaphores` — Array von `VkSemaphore` pro Frame für Swapchain-Image-Acquirement
+ `VulkanSynchronization.RenderFinishedSemaphores` — Array von `VkSemaphore` pro Frame für Render-Completion-Signaling
+ `VulkanSynchronization.InFlightFences` — Array von `VkFence` pro Frame für CPU–GPU Frame-Synchronisation
+ `VulkanRenderer.currentFrame` — Frame-Index zur Rotation zwischen Multi-Frame-in-Flight Synchronisationsprimitive
+ `VkSynchronisationModule` — neues Modul zur Kapselung aller Vulkan-Synchronisationsprimitive
+ `VkResourceModule` — neues Modul für GPU-seitige Ressourcen (Meshes, Vertex Buffer, Scene-Daten)

#### Verändert:
~ `VulkanSynchronization` — von Single-Frame auf Multi-Frame-in-Flight erweitert; alle Synchronisationsprimitive als Arrays implementiert
~ `VulkanCommandBuffer` — Index-basierter Zugriff auf Command Buffer Handles zur Unterstützung von Multi-Frame-in-Flight
~ `VulkanRenderer.RenderFrame()` — Frame-Loop erweitert um `currentFrame`-Index für Synchronisations- und Command-Buffer-Rotation
~ `VulkanSwapchain.DestroyFrameBuffer()` — Sichtbarkeit von `private` auf `internal` geändert zur Verwendung durch `VulkanSwapchainManager`
~ `VulkanSwapchain.DestroyRenderPass()` — Sichtbarkeit von `private` auf `internal` geändert zur Verwendung durch `VulkanSwapchainManager`
~ `VkFrameModule` → `VkRenderModule` — Namespace-Umbenennung zur präziseren Beschreibung der Verantwortlichkeit (Frame-Orchestrierung)
~ `VulkanScene` — von `Graphics/Vulkan` nach `VkResourceModule/VkSceneSubModule` verschoben zur Einhaltung der Modularchitektur

#### Gefixt:
* Vulkan Validation Errors — vollständige Frame-Synchronisation zwischen CPU und GPU korrekt implementiert
* Window Minimization Handling — keine Rendering-Fehler mehr bei minimiertem Fenster
* Swapchain Recreation — korrekte Zerstörung und Neuaufbau von Framebuffern und RenderPass bei Resize-Events

---

## 0.12.0.0 EDev 🔄 | 'Runtime & Dispose Lifecycle Separation' - 15.06.2026

Das Modul-Lifecycle-System wurde um eine dedizierte `Runtime`- und `Dispose`-Phase erweitert.
Module deklarieren ihr Runtime-Verhalten über `IRuntimeModule` ohne direkte Kenntnis des `EngineLoopBuilder`.
Ressourcen-Ownership wurde strikt von Runtime-Registrierung getrennt — `IDisposableModule` ist ausschließlich für Cleanup zuständig.
Der `EngineOrchestrator` führt nun sechs deterministische Phasen aus: Build → Wire → Validate → Activate → Runtime → Dispose.

> **Für nächste Schritte**
> - Vulkan-Backend erhält eigenen Orchestrator mit separatem Modul-Lifecycle
> - Backend-Module folgen identischer Runtime/Dispose-Architektur


### TKingEngine.Abstractions

Definiert Verträge für Modul-Lifecycle und Runtime-Registrierung.

#### Hinzugefügt:
+ `IRuntimeModule` — Vertrag für Module, die Runtime-Verhalten deklarieren
+ `IRuntimeRegistry` — Zentrale Registrierungs-Schnittstelle für Runtime-Systeme (Initializable, PreUpdate, PostUpdate, Render)

#### Verändert:
~ `IActivateableModule.Activate()` — Parameter `IEngineLoopBuilder` entfernt, Module kennen Loop-Infrastruktur nicht mehr
~ `IRuntimeRegistry` — `RegisterDisposable(object)` entfernt, Disposal ist keine Runtime-Verantwortung


### TKingEngine.Root

Orchestriert Modul-Lifecycle und Runtime-Registrierung.

#### Hinzugefügt:
+ `EngineOrchestrator.RunRuntimePhase(IRuntimeRegistry)` — Iteriert alle Module und ruft `IRuntimeModule.Runtime()` auf
+ `EngineOrchestrator.RunDisposePhase()` — Disposet alle Module in reverser Registrierungsreihenfolge
+ `OrchestratorRuntimeRegistry` — Interne Bridge zwischen `IRuntimeRegistry` und `IEngineLoopBuilder`

#### Verändert:
~ `EngineOrchestrator.CreateEngine()` — Runtime-Phase nach Activate-Phase eingebunden, OnClose triggert RunDisposePhase
~ `InputModule` — Implementiert `IRuntimeModule` + `IDisposableModule`, Loop-Registrierung in `Runtime()` verschoben, Cleanup in `Dispose()`
~ `RendererModule` — Implementiert `IRuntimeModule` + `IDisposableModule`, Loop-Registrierung in `Runtime()` verschoben, Cleanup in `Dispose()`
~ `WindowModule.Activate()` — Signatur ohne `IEngineLoopBuilder`, kein Loop-Zugriff mehr
~ `CursorModule.Activate()` — Signatur ohne `IEngineLoopBuilder`, kein Loop-Zugriff mehr

#### Entfernt:
- `InputModule` self-registration via `loop.Register*()` — vollständig in `Runtime(IRuntimeRegistry)` verschoben
- `RendererModule` self-registration via `loop.Register*()` — vollständig in `Runtime(IRuntimeRegistry)` verschoben

---

## 0.12.1.0 EDev 🔄 | 'Unified Module Context Architecture' - 15.06.2026

Einheitliches Modul-Konzept durch generische `IModuleContext`-Abstraktion eingeführt.
Die bisherige fragmentierte Modul-Registrierung wurde durch einen zentralen, typsicheren Kontext ersetzt, der Module über generische Lookup-Methoden bereitstellt.
Dies eliminiert die Notwendigkeit spezialisierter Kontext-Implementierungen wie `VulkanModuleContext` oder `EngineModuleContext` und führt zu einer konsistenten Dependency-Wiring-Architektur.

> **Für nächste Schritte**
> - Bestehende Module zu `IModule` migrieren
> - Wiring-Phase in Engine-Bootstrap integrieren


### TKingEngine.Abstraction

Definiert die Verträge für modulare Architektur und Runtime-Zugriff.

#### Hinzugefügt:
+ `IModule` — Basis-Interface für alle lifecycle-verwalteten Module mit `Name` Property
+ `IModuleContext` — Typsicherer Zugriff auf registrierte Engine-Module via `Get<T>()`, `TryGet<T>()` und `Has<T>()`

#### Verändert:
~ `IWireableModule.Wire()` — Parameter von spezifischem Kontext-Typ zu `IModuleContext` geändert, ermöglicht einheitliches Dependency-Wiring


### TKingEngine.Core

Implementiert die zentrale Modul-Registry für die Engine-Runtime.

#### Hinzugefügt:
+ `ModuleContext` — Thread-gebundene Implementierung von `IModuleContext` mit Dictionary-basierter Modul-Registry
+ `ModuleContext.Register<TModule>()` — Registriert Module-Instanzen während der Engine-Initialisierung

---

## 0.12.2.0 EDev 🔄 | 'Vulkan Module Architecture Foundation' - 15.06.2026

Grundlegende Modularchitektur für Vulkan-Rendering implementiert.
Die `ModuleRegistry` zentralisiert die Verwaltung aller Engine-Module und entkoppelt das Lifecycle-Management vom Core.
Logger-Prioritäten in `Root` und `Core` wurden präzisiert, um klare Verantwortlichkeiten während der Initialisierung zu gewährleisten.
Vulkan-Backend-Klassen wurden in eine einheitliche Ordnerstruktur verschoben, um die zukünftige Modularisierung zu unterstützen.

> **Für nächste Schritte**
> - TODOs an Module-Architektur von Vulkan anpassen
> - Backend und dessen Factory umschreiben
> - Runtime unter `VulkanRendererModule` implementieren
> - Frame-Generierung vorbereiten


### TKingEngine.Root

Die `Root`-Ebene orchestriert die Registrierung und Initialisierung aller Engine-Systeme.

#### Hinzugefügt:
+ `ModuleRegistry` — zentrale Registry für Lifecycle-Management aller Engine-Module

#### Verändert:
~ Logger-Prioritäten — Engine-Initialisierung erhält höhere Priorität, Modul-Logs wurden abgegrenzt
~ XML-Summaries — konsistentere technische Beschreibungen für öffentliche API


### TKingEngine.Core

Die `Core`-Ebene definiert Engine-Runtime und zentrale Systeme.

#### Verändert:
~ Logger-Ausgaben — Texte präzisiert, um Architekturhierarchie klarer darzustellen


### TKingEngine.Module

Die `Module`-Ebene enthält unabhängige Runtime-Systeme der Engine.

#### Hinzugefügt:
+ `VulkanRendererModule` — Modul-Wrapper für Vulkan-Rendering-System
+ `IModule` — Interface für modulare Engine-Systeme mit Lifecycle-Hooks

#### Verändert:
~ Projektstruktur — `BackendVulkan`-Klassen in `Vulkan/`-Ordner verschoben zur Vereinheitlichung der Namespace-Struktur

---

## 0.12.3.0 EDev ✅ | 'Vulkan Backend Module System Injection Architecture' - 19.06.2026

Das Vulkan-Backend wurde vollständig auf eine injektionsbasierte Modul-Architektur umgestellt.
`VulkanOrchestrator` erstellt keine eigenen `ModuleContext`, `ModuleRegistry` oder `RuntimeRegistry`-Instanzen mehr — alle drei werden vom `EngineOrchestrator` (Engine Composition Root) erstellt und durch die gesamte Abhängigkeitskette bis zum Backend durchgereicht.
Dies etabliert ein engine-globales Modulsystem, das backend-unabhängig und wiederverwendbar ist.

> **⚠️ Für nächste Schritte**
> - Modulsystem ist stark gewachsen und vermischt Verantwortlichkeiten
> - Trennung von Engine-Core-Modulen und Backend-spezifischen Modulen erforderlich
> - Dependency-Injection-Container evaluieren zur Reduktion manueller Verkettung
> - Context-Propagierung vereinfachen (aktuell 6 Dateien für eine Abhängigkeit)

---

### TKingEngine.Root

Engine Composition Root und zentrale Orchestrierung aller Subsysteme.

#### Verändert:
~ `EngineOrchestrator` — erstellt `ModuleContext`, `ModuleRegistry` und `RuntimeRegistry` als engine-globale Singleton-Instanzen; `RuntimeRegistry` wird vor `RunActivatePhase()` im `window.Loaded`-Handler erstellt und als `Func<IRuntimeRegistry>` an `RendererModule` übergeben
~ `RendererModule` — empfängt `IModuleRegistry` und `Func<IRuntimeRegistry>` per Konstruktor-Injektion; speichert `IModuleContext` während `Wire()` und leitet alle drei über `RendererContext` an die Backend-Factory weiter

---

### TKingEngine.Infrastructure

Kommunikationsschicht zwischen Engine-Core und plattformspezifischen Backends.

#### Verändert:
~ `VulkanOrchestrator` — entfernt `new ModuleContext()` und `new ModuleRegistry()`; erhält `IModuleContext`, `IModuleRegistry` und `IRuntimeRegistry` als `readonly`-Felder per Konstruktor-Injektion; `RunRuntimePhase()` hinzugefügt zur vollständigen Lifecycle-Ausführung (Register → Build → Wire → Validate → Activate → Runtime → Dispose)
~ `VulkanRendererBackendFactory` — empfängt `IModuleContext`, `IModuleRegistry` und `IRuntimeRegistry` per Konstruktor und reicht sie unverändert an `VulkanOrchestrator` weiter
~ `RendererContext` — neue Properties `ModuleContext`, `ModuleRegistry` und `RuntimeRegistry` als direkte Referenzen (keine `Func<>`-Wrapper); trägt das engine-globale Modulsystem durch den Resolver zur Factory
~ `RendererBackendResolver` — instantiiert `VulkanRendererBackendFactory` mit `context.ModuleContext`, `context.ModuleRegistry` und `context.RuntimeRegistry`

---

### TKingEngine.Abstractions

Verträge und Interfaces für engine-weite Systeme.

#### Keine Änderungen
(Alle verwendeten Interfaces waren bereits vorhanden: `IModuleContext`, `IModuleRegistry`, `IRuntimeRegistry`)

---

## 0.13.0.0 EDev 🔄 | 'Architecture V3.0 Phase 1: Composition Lifecycle & Registry Separation' - 21.06.2026

Erste Phase der Architektur-Überarbeitung auf Version 3.0 zur strikten Trennung von Systemverantwortlichkeiten eingeleitet.
Der Engine-Lifecycle und die Modul-Registrierung wurden aus der alten Struktur gelöst und in das neue, dedizierte Layer `TKingEngine.Composition` überführt.
Diese Entkopplung bereitet die Plattform auf die bevorstehende Migration des Vulkan-Subsystems in ein reines Lifecycle-Kontext-System sowie die Auslagerung des Window-Systems vor.

> **Für nächste Schritte**
> - ⚠️ `TKingEngine.Assets` Blueprint-Architektur finalisieren
> - ⚠️ Vulkan-Subsystem vom modularen System auf ein dediziertes GPU-Lifecycle-Context-System umbauen
> - ⚠️ Window-System aus `TKingEngine.Core` auskapseln und in `TKingEngine.Module` überführen
> - ⚠️ `EngineOrchestrator` aufteilen zwischen Lifecycle (Core) und Aktivierung/Dispose (Root)

### TKingEngine.Composition

Das `Composition`-Layer übernimmt die Registrierung, Orchestrierung, Kontextverwaltung und die Definition des granularisierten Modul-Lifecycles der Engine.

#### Hinzugefügt:
+ `IModule` — Basis-Vertrag für alle Engine-Module innerhalb des neuen Lifecycle-Systems
+ `IBuildableModule` — Lifecycle-Schnittstelle für die Initialisierungs- und Bauphase von Modulen
+ `IConfigurableModule` — Schnittstelle zur injector-basierten Konfiguration von Modul-Parametern
+ `IWireableModule` — Interface für die herstellerunabhängige Abhängigkeitsverkabelung (Wiring)
+ `IValidatableModule` — Vertrag zur Verifizierung der Modul-Integrität vor der Aktivierung
+ `IActivateableModule` — Lifecycle-Schnittstelle für die explizite Aktivierungsphase im Engine-Kontext
+ `IRuntimeModule` — Schnittstelle für Module, die aktive Logik innerhalb der Runtime-Schleife ausführen
+ `IDisposableModule` — Interface zur deterministischen Ressourcenbereinigung (Dispose) beim Engine-Shutdown
+ `ModuleRegistry` — Zentrale Implementierung zur Registrierung und Verwaltung von Engine-Modulen
+ `RuntimeRegistry` — Spezifische Engine-Registry zur Verwaltung aktiver Runtime-Module während der Ausführung
+ `IModuleRegistry` — Abstraktionsebene über die Modulregistrierung zur Entkopplung der Subsysteme
+ `IRuntimeRegistry` — Abstraktionsebene für den kontrollierten Zugriff auf die Runtime-Module
+ `IModuleContext` — Interface für den isolierten Modul-Ausführungskontext und Service-Provider
+ `ModuleContext` — Konkrete Implementierung des Kontextes zur Weitergabe globaler Engine-Zustände an Module

---

## 0.13.1.0 EDev 🔄 | 'Architecture V3.0 Phase 2: Refactor: WindowManager Migration to Modules & IWindowHost Abstraction' - 21.06.2026

Das Window-System wurde erfolgreich aus dem `TKingEngine.Core`-Layer ausgekapselt und als eigenständiges Modul in `TKingEngine.Module` integriert.
Zur Vermeidung zirkulärer Abhängigkeiten und zur Gewährleistung der Inversion of Control wurde ein dediziertes Interface im Abstraktions-Layer eingeführt.
Der `EngineLoop` greift nun entkoppelt via Dependency Injection auf das Window-Subsystem zu, während der `EngineOrchestrator` für den angepassten Lifecycle angepasst wurde.

> **Für nächste Schritte**
> - ⚠️ Vulkan-Subsystem vom modularen System auf ein dediziertes GPU-Lifecycle-Context-System umbauen
> - ⚠️ `EngineOrchestrator` weiter aufteilen zwischen Lifecycle (Core) und Aktivierung/Dispose (Root)

### TKingEngine.Abstraction

Die `Abstraction`-Ebene definiert Verträge, Interfaces und gemeinsame Typdefinitionen der Public API zur Entkopplung der Engine-Systeme.

#### Hinzugefügt:
+ `IWindowHost` — Neues Interface im Namespace `TKingEngine.Abstractions.Module.Window` zur Abstraktion des Window-Hosts für das `Core`-Layer


### TKingEngine.Core

Die `Core`-Ebene steuert den Engine-Lifecycle, die Runtime, das Timing sowie zentrale Event-Schleifen.

#### Verändert:
~ `EngineLoop` — Nutzt nun das abstrahierte `IWindowHost`-Interface über Dependency Injection statt einer direkten Kopplung
~ `EngineOrchestrator` — Anpassung der Orchestrierungs-Logik an die neue Modul-Struktur und den verschobenen Window-Lifecycle
- `WindowManager` — Vollständig aus diesem Layer entfernt, um die Core-Zuständigkeiten zu reduzieren


### TKingEngine.Module

Die `Module`-Ebene enthält eigenständige Runtime-Systeme und funktionale Engine-Komponenten.

#### Hinzugefügt:
+ `WindowManager` — Aus `Core` hierher verschoben; verwaltet nun als eigenständiges Modul die fensterspezifischen Subsysteme
+ `WindowModule` — Neues Modul zur Kapselung und Initialisierung des `WindowManager` innerhalb des neuen Composition-Lifecycles

---

## 0.13.2.0 EDev 🔄 | 'Architecture V3.0 Phase 3: Split EngineOrchestrator into Core and Bootstrap' - 21.06.2026

Der `EngineOrchestrator` wurde aufgeteilt, um die Zuständigkeiten des Engine-Starts strikt zu trennen.
Die Verantwortung für den eigentlichen Bau (Build) und die initiale Zusammensetzung der Engine wurde in die neue Klasse `EngineBootstrap` im `Root`-Layer ausgelagert.
Der `EngineOrchestrator` im `Core`-Layer konzentriert sich nun ausschließlich auf die Steuerung des aktiven Lifecycles und der Laufzeit-Phasen.

> **Für nächste Schritte**
> - ⚠️ Vulkan-Subsystem vom modularen System auf ein dediziertes GPU-Lifecycle-Context-System umbauen

### TKingEngine.Root

Das `Root`-Layer übernimmt die Registrierung, Orchestrierung und den zentralen Einstiegspunkt der Engine.

#### Hinzugefügt:
+ `EngineBootstrap` — Neue Klasse zur Abwicklung des Engine-Build-Prozesses und der initialen Registrierungs-Orchestrierung


### TKingEngine.Core

Die `Core`-Ebene steuert den Engine-Lifecycle, die Runtime, das Timing sowie zentrale Event-Schleifen.

#### Verändert:
~ `EngineOrchestrator` — Zuständigkeiten für den Engine-Build entfernt; fokussiert sich nun rein auf die Steuerung des Lifecycles und der Modul-Aktivierung

---

## 0.13.3.0 EDev 🔄 | 'Architecture V3.0 Phase 4: CoreModule Removal & Central Context Exposure' - 21.06.2026

Das `CoreModule` wurde vollständig entfernt, um die konzeptionelle Inkonsistenz zu bereinigen, da der `Core` die Engine selbst darstellt und kein modulares Subsystem ist.
Zentrale Kernkomponenten wie der `EventBus` und `TimeManager` werden nun direkt über den Orchestrator instanziiert und verwaltet.
Dadurch können nachfolgende Module diese globalen Dienste konsistent und ohne den Overhead einer künstlichen Modulkapselung direkt beziehen.

> **Für nächste Schritte**
> - ⚠️ Vulkan-Subsystem vom modularen System auf ein dediziertes GPU-Lifecycle-Context-System mit Backend umbauen
> - ⚠️ Shader-, Textur- und Mesh-Module auf Basis des neuen Vulkan-Kontextes vorbereiten

### TKingEngine.Core

Die `Core`-Ebene steuert den Engine-Lifecycle, die Runtime, das Timing sowie zentrale Event-Schleifen.

#### Verändert:
~ `EngineOrchestrator` — Instanziiert und verwaltet nun `EventBus` und `TimeManager` direkt, um sie für andere Module bereitzustellen

#### Entfernt:
- `CoreModule` — Redundante Modulkapselung entfernt, da Core-Systeme direkt über den Lifecycle verwaltet werden

---

## 0.13.4.0 EDev ✅ | 'Vulkan Context Migration & Frame Lifecycle Abstraction' - 23.06.2026

Das Vulkan-Rendering-Subsystem wurde offiziell auf ein kontextbasiertes System umgestellt und erfolgreich integriert.
Zur Abstraktion der Render-Pipeline wurden neue Schnittstellen für das Frame- und Backend-Management eingeführt sowie die Namespace-Struktur im Core-Layer bereinigt.
Zudem wurden die internen Dokumentationsrichtlinien für Template-Prompting, Emoji-Nutzung und Lesestruktur aktualisiert, während architekturbedingte Namespace-Anpassungen durchgeführt wurden.

> **Für nächste Schritte**
> - ⚠️ God-Classes im Vulkan-Context-System aufbrechen und Code-Struktur optimieren
> - ⚠️ Dokumentation des neuen Infrastruktur-Codes erweitern und Kontrollflüsse verbessern
> - ⚠️ Sichtbarkeiten zahlreicher Klassen von `public` auf `internal` restrukturieren zur Kapselung der Engine-Interna

### TKingEngine.Abstraction

Verträge, Interfaces, gemeinsame Typdefinitionen und Public API.

#### Hinzugefügt:
+ `FrameContext` — Datenkontext zur Kapselung von frame-spezifischen Laufzeit- und Render-Informationen
+ `IFrameLifecycle` — Interface zur Definition und Steuerung des wiederkehrenden Frame-Lebenszyklus
+ `IRendererBackend` — Abstraktionsebene für das zugrundeliegende Grafik- und Render-Backend
+ `IRendererBackendFactory` — Fabrik-Schnittstelle zur entkoppelten Erzeugung von `IRendererBackend`-Instanzen


### TKingEngine.Core

Engine-Lifecycle, Runtime, Timing, Event-Systeme und globale Kontexte.

#### Hinzugefügt:
+ `EngineFrameLifecycle` — Neue Kernkomponente zur Orchestrierung der einzelnen Frame-Phasen innerhalb der Runtime

#### Verändert:
~ `Lifecycle` (Namespace) — Beinhaltet nun die bereinigten Typen des ehemaligen `.Core.Engine`-Namespace
~ `Frame` (Namespace) — Neuer dedizierter Sub-Namespace zur Verwaltung frame-spezifischer Ausführungslogik

#### Entfernt:
- `.Core.Engine` (Namespace) — Namespace vollständig aufgelöst, um die logische Struktur in `.Core.Lifecycle` und `.Core.Frame` zu überführen


### TKingEngine.Infrastructure

Kommunikation zwischen Wrappern, Plattformcode und Engine-Systemen.

#### Verändert:
~ `Vulkan` — Subsystem von der modularen Struktur vollständig auf ein Context-basiertes System umgestellt

---

## 0.13.5.0 EDev 🔄 | 'Architecture V3.1: Service Decoupling & Vulkan Kapselung' - 26.06.2026

Einführung der Service-Vermittlung zur vollständigen Entkopplung von `Root` und `Infrastructure`.
Durch das neue Service-System in `TKingEngine.Composition` und die Kapselung interner Vulkan-Strukturen wurde das fundamentale Architekturziel eingeleitet, direkte Abhängigkeiten auf Implementierungsdetails aufzulösen und die Austauschbarkeit der Plattform-Backends sicherzustellen. Zudem wurde das Datenmodell durch die Überführung des Vertex-Structs in das Abstraktions-Layer bereinigt.

> **Für nächste Schritte**
> - ⚠️ Remigration der Root-Infrastruktur-Abhängigkeiten (Ziel: `Root` darf `Infrastructure` nicht mehr direkt auf Code-Ebene kennen)
> - ⚠️ Umstellung der verbleibenden Subsysteme (`InputModule`, `Window`, `Cursor`) von `public` auf `internal`
> - ⚠️ Bereinigung von God-Classes und Namespace-Konsolidierung innerhalb des Vulkan-Infrastruktur-Contexts

### TKingEngine.Abstraction

Verträge, Interfaces, gemeinsame Typdefinitionen und Public API.

#### Hinzugefügt:
+ `IModuleServices` — Schnittstelle zur typsicheren Bereitstellung von Infrastruktur-Factories für Module
+ `IRendererBackendServices` — Abstraktions-Vertrag für das Abrufen von Renderer-Backend-Komponenten
+ `Vertex` — Unabhängiges Daten-Struct für Vertex-Informationen, vollständig aus der Vulkan-Kopplung gelöst


### TKingEngine.Composition

Das `Composition`-Layer übernimmt die Registrierung, Orchestrierung, Kontextverwaltung und die Definition des granularisierten Modul-Lifecycles der Engine.

#### Hinzugefügt:
+ `IModuleServices` — Generischer Vertrag für die Lookup-Infrastruktur von Subsystem-Diensten
+ `ModuleServices` — Konkrete Implementierung des Service-Lookup-Zentrums
+ `IModuleServiceRegistry` — Schnittstelle zur Registrierung von anwendungsweiten Infrastruktur-Factories
+ `ModuleServiceRegistry` — Implementierung der Service-Registrierungsdatenbank
+ `IActivatableModule` — Überarbeitetes Lifecycle-Interface im Namespace `TKingEngine.Composition.Lifecycle` zur geordneten Ressourcen-Akquise nach dem Fenster-Load via `IModuleServices`


### TKingEngine.Infrastructure

Kommunikation zwischen Wrappern, Plattformcode und Engine-Systemen.

#### Hinzugefügt:
+ `RendererBackendServices` — Konkrete Implementierung der Abstraktion `IRendererBackendServices` zur Factory-Erzeugung
+ `VulkanVertexDescription` — Spezifische Infrastruktur-Klasse zur Übersetzung des abstrakten `Vertex`-Structs in Vulkan-Pipelines

#### Verändert:
~ `Vulkan` (Subsystem) — Nahezu vollständige Umstellung aller internen Klassen und Backend-Typen von `public` auf `internal` zur Durchsetzung strikter Kapselung
~ Namespace-Struktur — Neuordnung aller Vulkan-spezifischen Typen zur Angleichung an die Architektur-Verfassung V3.1

---

## 0.13.6.0 EDev 🔄 | 'Input System Pipeline Refactoring & Layer Separation' - 30.06.2026

Das Input-System wurde vollständig nach dem Vorbild der Render-Pipeline in ein entkoppeltes Pipeline-Modell (Manager → Resolver → Backend) umstrukturiert.
Die direkten Abhängigkeiten des `InputModule` zur Infrastruktur wurden vollständig eliminiert; die gesamte Kommunikation und Instanziierung erfolgt nun architekturgerecht über die `IModuleServices`-Registrierung im `EngineBootstrap`. Die öffentliche API für den Game-Layer wurde durch die Konsolidierung von Kontext- und Registry-Schnittstellen in ein zentrales `IInput`-Interface massiv verschlankt.

> **Für nächste Schritte**
> - ⚠️ Cursor-Klassen wieder einkommentieren und an das neue Input-Pipeline-System anpassen
> - ⚠️ Window- und Cursor-System final auf `internal` Sichtbarkeit umstellen
> - ⚠️ Migration zur vollständigen Entfernung direkter Infrastruktur-Kenntnisse im Root-Layer fortsetzen

### TKingEngine.Abstraction

Verträge, Interfaces, gemeinsame Typdefinitionen und Public API.

#### Hinzugefügt:
+ `IInputBackendDevice` — Abstraktion eines physischen oder virtuellen Eingabegeräts auf Backend-Ebene
+ `IInputBackendFactory` — Fabrik-Schnittstelle zur Erzeugung von Backend-Eingabegeräten
+ `IInputBackendResolver` — Schnittstelle zur plattformspezifischen Auflösung des aktiven Input-Backends
+ `IInputBackendServices` — Service-Schnittstelle zur Bereitstellung der Input-Infrastruktur für Module
+ `IInputManager` — Schnittstelle für das Input-Management zur Steuerung von Ticks, Lifecycle und Geräte-Anbindung (DI)
+ `IInputRuntime` — Schnittstelle für die Integration des Input-Moduls in die Engine-Runtime-Schleife
+ `IWindowInputContext` — Schnittstelle zur Kopplung des Fenster-Systems mit dem Eingabe-Kontext
+ `InputBackendSettings` — Abstrakte Basisklasse für plattformübergreifende Input-Konfigurationen
+ `SilkNetInputSettings` — Spezifische Konfigurationsklasse für das Silk.NET-Input-Backend

#### Verändert:
~ `IInput` — Fungiert nun als aggregierte Hauptschnittstelle für die Public API; integriert die Interfaces `IInputQuery`, `IInputRegistry` und `IInputContextService` direkt
~ `IWindow` — Erweitert um die Methode `CreateInput()`, welche ein `IWindowInputContext` zurückgibt
~ `Vertex` — XML-Dokumentation (Summarys) vollständig aktualisiert

#### Entfernt:
- `IGameContext` — Aus der Public API entfernt, da die Funktionalitäten in die überarbeitete Input-Schnittstelle integriert wurden


### TKingEngine.Composition

Das `Composition`-Layer übernimmt die Registrierung, Orchestrierung, Kontextverwaltung und die Definition des granularisierten Modul-Lifecycles der Engine.

#### Verändert:
~ `ModuleServiceRegistry`, `IModuleServiceRegistry` — XML-Dokumentation vollständig erneuert und präzisiert
~ `ModuleServices`, `IModuleServices` — Dokumentations-Updates bezüglich der neuen Input-Dienste
~ `Lifecycle`-Klassen — Umfassende Aktualisierung der XML-Dokumentationskommentare zur Lifecycle-Spezifikation


### TKingEngine.Core

Engine-Lifecycle, Runtime, Timing, Event-Systeme und globale Kontexte.

#### Verändert:
~ `EngineOrchestrator` — Summarys und interne Kommentare an die erweiterte Service-Infrastruktur angepasst
~ `GameContext` — Anpassung der Implementierung an das veränderte `IGameContext`-Schnittstellenmodell


### TKingEngine.Infrastructure

Kommunikation zwischen Wrappern, Plattformcode und Engine-Systemen.

#### Hinzugefügt:
+ `SilkNetInputBackendDevice` — Konkrete Implementierung des Backend-Geräts basierend auf Silk.NET
+ `SilkNetInputBackendFactory` — Werkzeugklasse zur Erzeugung der Silk.NET-Eingabekontexte
+ `InputBackendFactory` — Übergreifende Fabrik zur Bereitstellung von Input-Backends
+ `InputBackendResolver` — Konkrete Auswahllogik für das aktive Eingabesystem

#### Verändert:
~ Namespace `Input/SilkNet` → `Input/API/Silk.Net/SourceCodes` — Umbenannt zur Gewährleistung der Austauschbarkeit über den Resolver
~ `RendererBackendResolver` — Summarys erneuert; Switch-Anweisung um eine Standard-Fallunterscheidung (`_ =>`) zur konsolidierten Fehlerbehandlung (`logger.Error` und `throw`) erweitert
~ `IRendererBackendServices`, `VulkanVertexDescription`, `RendererBackendContext`, `RendererBackendServices` — XML-Summarys vollständig überarbeitet
~ Input-Converter und Device-Klassen — Umfassende Aktualisierung und Bereinigung der Dokumentations-Summarys

#### Entfernt:
- Cursor-Klassen — Temporär auskommentiert aufgrund der fundamentalen Umstellung der Input-Pipeline


### TKingEngine.Module

Die `Module`-Ebene enthält eigenständige Runtime-Systeme der Engine.

#### Verändert:
~ `WindowManager` — Methode `CreateInput()` implementiert, um den `IWindowInputContext` via Fenster-Instanz bereitzustellen
~ Input-Module-Klassen — Sämtliche XML-Dokumentationskommentare überarbeitet und an die neue Pipeline-Architektur angepasst


### TKingEngine.Root

Registrierung, Orchestrierung und zentraler Einstiegspunkt der Engine.

#### Verändert:
~ `EngineBootstrap` — Anpassung der Modul-Registrierung; `InputModule` wird nun vollständig entkoppelt über die neuen `IInputBackendServices` und `IInputRuntime` innerhalb des Service-Containers verkabelt

---

## 0.14.0.0 EDev ✅ | 'Architecture V3.3 Finally: Full Pipeline Standardization' - 03.07.2026

Meilenstein der Architektur-Überarbeitung (V3.3) erreicht. Jedes funktionale Engine-Modul wurde vollständig auf das standardisierte Pipeline-Muster (Service, Resolver, Context) innerhalb von `TKingEngine.Infrastructure` umgestellt.
Das `WindowModule` besitzt nun ein Singleton-Verhalten und wird als einziges Modul bereits in der `Wire`-Phase instanziiert, während alle anderen Module und deren interne Resolver ausnahmslos in der `Activate`-Phase initialisiert werden, um Lifecycle-Konflikte und Abhängigkeiten sauber aufzulösen. Die öffentliche API wurde durch die Bereinigung des Cursor- und Maus-Systems (Scroll, Movement) sowie die Erweiterung der Eingabe-Tasten finalisiert.

> **Für nächste Schritte**
> - ⚠️ Konzeptionierung und Auslagerung des neuen `TKingEngine.Backend`-Layers als dedizierte Brücke
> - ⚠️ Umstellung aller Module auf instanzbasierte Architekturen zur Vorbereitung von Multi-Systemen
> - ⚠️ Umbau des Window-Systems zur Unterstützung von echten Multi-Window-Szenarien

### TKingEngine.Abstraction

Verträge, Interfaces, gemeinsame Typdefinitionen und Public API.

#### Hinzugefügt:
+ `ICursor` — Neue eigenständige Public API zur entkoppelten Steuerung des System-Cursors
+ `MouseMovement` — Abstrahierte Datenstruktur für Mausbewegungen innerhalb der öffentlichen API
+ `Scroll` — Abstraktion für Mausrad-Schnittstellen und Scroll-Zustände

#### Verändert:
~ `Mathematics` — Erste mathematische Basistypen und Hilfsfunktionen für zukünftige Kern-Upgrades erweitert
~ `MouseButton` — Enum-Erweiterung um zusätzliche Maustasten (Button 6 bis Button 12) zur Unterstützung von erweiterten Eingabegeräten


### TKingEngine.Core

Engine-Lifecycle, Runtime, Timing, Event-Systeme und globale Kontexte.

#### Verändert:
~ `EngineOrchestrator` — Lifecycle-Ablauf strikt angepasst: Resolvers werden nun zwingend in der `Activate`-Phase gestartet, um plattformspezifische Initialisierungsfehler zu verhindern


### TKingEngine.Infrastructure

Kommunikation zwischen Wrappern, Plattformcode und Engine-Systemen.

#### Hinzugefügt:
+ `SilkNetCursorDevice` — Namensanpassung für das Silk.NET-Cursor-Subsystem zur Durchsetzung der neuen Namenskonsistenz

#### Verändert:
~ Benennungskonvention — Alle plattformspezifischen Klassen wurden einheitlich auf das Präfix `SilkNet[Klassenname]` (analog zu `Vulkan[Klassenname]`) umgestellt
~ `CursorDevice` — Vollständiger Ersatz für den alten `CursorController` unter Einhaltung des Device-Musters

#### Entfernt:
- `CursorController` — Veraltete Controller-Klasse zugunsten des neuen Pipeline-Modells entfernt


### TKingEngine.Module

Die `Module`-Ebene enthält unabhängige Runtime-Systeme der Engine.

#### Verändert:
~ `WindowModule` — Erhält ein kontrolliertes Singleton-Verhalten und erzwingt als einzige Ausnahme die Initialisierung während der `Wire`-Phase, damit andere Module im `Activate` den initialisierten Grafik- und Fensterkontext fehlerfrei abfragen können

---

## 0.14.1.0 EDev ✅ | 'Mathematics & Geometry Scalation' - 07.07.2026

Das mathematische Fundament der Engine wurde vollständig skaliert und von einer monolithischen Hilfsklasse in performante, eigenständige Primitiv-Datentypen überführt.
Diese neuen mathematischen und geometrischen Typen im Abstraktions-Layer bilden die architektonische Grundlage für das kommende Chunk-, Kamera- und Voxel-System.
Zudem wurde im Infrastruktur-Layer das Mapping für externe Silk.NET-Vektortypen typensicher gekapselt und Altsysteme isoliert.

> **Für nächste Schritte**
> * ⚠️ Evaluierung zweier neuer Layer: `TKingEngine.Backend` (oder `BridgeBackend`) sowie `TKingEngine.Math` (oder `Logic`)
> * ⚠️ Aufteilung und Bereinigung der Dokumente für maximale menschliche und AI (ohne Rules-Slope)
> * ⚠️ Erweiterung des Vulkan-Backends auf vier interne Ebenen zur sauberen API-Exposition von `IRenderer`, `IShader`, `ITexture` und `IMesh`
> * ⚠️ Re-Implementierung der Kern-Features (Chunks, Blöcke, Kamera) abseits der alten Singleton-Architektur

### TKingEngine.Abstraction

Verträge, Interfaces, gemeinsame Typdefinitionen und Public API.

#### Hinzugefügt:

- `Vec2D` — Primitiver `struct` für 2D-Vektoroperationen
- `Vec3D` — Primitiver `struct` für 3D-Vektoroperationen (Basis für Welt- und Chunkteile)
- `Vec4D` — Primitiver `struct` für 4D-Vektoroperationen und homogene Koordinaten
- `Quat` — Mathematischer `struct` für Quaternion-Rotationen (Vorbereitung für das `CameraModule`)
- `Mat4x4` — `struct` für 4x4-Transformations- und Projektionsmatrizen
- `Aabb` — Geometrischer `struct` für achsenausgerichtete Begrenzungsboxen (Frustum-Culling/Kollision)
- `Frustum` — Geometrischer `struct` zur Definition des Sichtvolumens der Kamera
- `Plane` — Geometrischer `struct` für mathematische Ebenenberechnungen
- `Ray` — Geometrischer `struct` für Strahldefinitionen (Vorbereitung für Voxel-Picking/Raycasting)

#### Entfernt:

- `Mathematics` — Monolithische statische Klasse vollständig aufgelöst und in spezifische Structs partitioniert

### TKingEngine.Infrastructure

Kommunikation zwischen Wrappern, Plattformcode und Engine-Systemen.

#### Hinzugefügt:

- `SilkNetWindowMappingExtensions` — Dedizierte Konvertierungsklasse zur Übersetzung von Silk.NET `Vector2D` in engine-eigene Typen

#### Verändert:

- `SilkMappingExtensions` — In den Altdaten-Ordner (`Old/`) verschoben, vollständig auskommentiert und als inaktiv deklariert

---

### 📊 Halbjahres-Bilanz: TKingEngine (10.01.2026 – 07.07.2026)

Ein Blick auf die nackten Fakten und die Evolution des Systems innerhalb der ersten sechs Monate:

- **Januar 2026 (Die Geburt):** Start des Projekts als Hobby-Experiment. Erste Gehversuche mit monolithischen Klassen und der typischen "Alles-kennt-alles"-Architektur (Singletons).
- **März/April 2026 (Die Entkopplung):** Erste funktionale Voxel-Experimente (DDA-Raycasting). Die Erkenntnis reift, dass Singletons die Skalierung blockieren.
- **Juni 2026 (Der Architektur-Sturm):** Radikale Transformation auf **Architektur V3.0 bis V3.3**.
- Einführung des 7-Schichten-Modells (`Abstraction` bis `Root`).
- Strikte Kapselung von Vulkan und dem Window-System weg vom Kern hin zu `Infrastructure` und `Module`.
- Einführung des granularen Generation-Lifecycles (`Build` $\rightarrow$ `Activate` $\rightarrow$ `Runtime`).


- **Juli 2026 (Das Fundament steht):** Das System ist kein unkontrollierter Prototyp mehr.
- Mit dem heutigen Math- und Geometry-Update sind die Weichen gestellt, um komplexe Systeme (Chunks/Kameras) deterministisch und ohne Architekturfehler einzubinden.

---

## 0.14.2.0 EDev 🔄 | 'Documentation Overhaul & Knowledge Base System' - 24.07.2026

Start eines umfassenden, engine-weiten Dokumentations-Overhauls zur Etablierung relevanter Wissensstandards.
Innerhalb des neuen Dokumentations-Fundaments (TKE.Docu) wurden strikte Richtlinien für Inline-Code-Dokumentation (XML) sowie tiefgehende Architektur-Dokumente (Markdown) definiert. Das Markdown-System ist so strukturiert, dass das Repository direkt als lokales Obsidian-Wiki genutzt werden kann.
Als erste praktische Anwendung des neuen Standards wurden die zentralen Kernklassen EngineOrchestrator und EngineLifecycle im Core-Layer vollständig mit den neuen XML-Strukturen und Emoji-Vokabularen neu dokumentiert.

>**Für nächste Schritte**
>
> -⚠️ Erstellung der ausführlichen Markdown-Architekturdateien (.md) für EngineOrchestrator und EngineLifecycle als Referenz-Prototypen für LLMs und Entwickler
> -⚠️ Schrittweise Ausrollung des neuen XML-Standards auf alle verbleibenden Klassen und Module der Engine
> -⚠️ Vollständige Dokumentation der gesamten ENGINE-Systeme auf XML- und Markdown-Ebene

### TKingEngine.Documentation

- Zentrales Regelwerk, Templates und Standardisierungen für die Engine-Dokumentation.

#### Hinzugefügt:

- XML Architektur — Richtlinie für den strukturellen Aufbau und die Gültigkeitsbereiche von XML-Kommentaren im Quellcode
- XML Emoji Vokabular — Definierter Symbol-Katalog zur visuellen Kategorisierung und Ästhetik von Code-Elementen
- XML Muster — Standardisierte Templates für Klassen, Konstruktoren, Felder, Eigenschaften, Funktionen und Helper-Funktionen

- Markdown Architektur — Konzept zur Auslagerung von Architektur-Entscheidungen, Entwurfsmustern und Kontextfragen über den XML-Rahmen hinaus
- Markdown Muster — Template für Obsidian-kompatible Markdown-Dateien zur Bereitstellung eines lokalen Projekt-Wikis

### TKingEngine.Core

Engine-Lifecycle, Runtime, Timing, Event-Systeme und globale Kontexte.

#### Verändert:

- EngineOrchestrator — XML-Dokumentation vollständig gemäß neuem Standard überarbeitet (Existenz-, Kontext- und Symbolbeschreibung)
- EngineLifecycle — XML-Dokumentation vollständig nach dem neuen XML-Muster neu verfasst