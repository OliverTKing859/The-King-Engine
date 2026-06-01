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
