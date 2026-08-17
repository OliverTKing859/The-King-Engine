# TODO – Architektur-Sanierung

## 🪟 Window-System

### Grundarchitektur

* [ ] `IWindow` und `IWindowContext` fachlich neu bewerten und Verantwortlichkeiten sauber trennen
* [ ] `WindowFacade` und `WindowContext` auf ihre tatsächlichen Aufgaben reduzieren
* [ ] Window-System vollständig vom `EngineLoop` entkoppeln
* [ ] Window-System vollständig vom konkreten Game entkoppeln
* [ ] Prüfen, ob `Run()` weiterhin Bestandteil von `IWindow` sein soll
* [ ] Window-Lifecycle unabhängig vom Engine-Lifecycle modellieren
* [ ] Window-Events von Engine-Frame-Events trennen

### Window Management

* [ ] `WindowManager` / zentrale Window-Verwaltung entwerfen
* [ ] Unterstützung für mehrere gleichzeitig existierende Windows vorbereiten
* [ ] Window-Instanzen eindeutig identifizierbar machen
* [ ] Main Window nicht mehr als implizites „einziges Window“ voraussetzen
* [ ] Window-Erstellung und Window-Zerstörung sauber verwalten
* [ ] Window-spezifische Zustände kapseln

### Window Context

* [ ] `IWindowContext` als technische Context-Abstraktion überprüfen
* [ ] Native Handle Context sauber vom Input Context trennen
* [ ] `IWindowInputContext` fachlich definieren statt nur als Marker-Interface
* [ ] Sicherstellen, dass Input und Cursor denselben Window-Input-Context nutzen können
* [ ] Lifecycle des Input Context eindeutig an das Window binden
* [ ] Null-/Initialisierungszustände des Contexts sauber behandeln
* [ ] `SilkNetWindowInputContext` entsprechend der finalen Abstraktion überarbeiten

### Configuration

* [ ] Window-Konfiguration vom konkreten Engine-Projekt lösen
* [ ] Game/Application soll Window-Daten definieren können
* [ ] Titel, Auflösung, Fullscreen, Borderless, Resizable etc. nicht fest in der Engine hinterlegen
* [ ] Konfiguration für mehrere Windows vorbereiten
* [ ] Prüfen, welche Window-Eigenschaften statisch und welche Runtime-State sind

### Engine Integration

* [ ] `EngineBootstrap` von Window-spezifischer Logik entlasten
* [ ] `EngineLoop` nicht mehr direkt an ein einzelnes `IWindow` koppeln
* [ ] `Loaded` nicht mehr als allgemeiner Trigger für die gesamte Runtime-Aktivierung missbrauchen
* [ ] Window-Lifecycle und Engine-Lifecycle sauber miteinander koordinieren
* [ ] Close-/Dispose-Kette für mehrere Windows definieren
* [ ] Frame-/Update-/Render-Verantwortlichkeiten neu verteilen

### Silk.NET Backend

* [ ] `SilkNetWindowDevice` nach der neuen Architektur umbauen
* [ ] `SilkNetWindowBackend` entsprechend anpassen
* [ ] Native Window Creation vom Engine Lifecycle entkoppeln
* [ ] `CreateInput()` sauber in den Window-Lifecycle integrieren
* [ ] Native Handle Zugriff überprüfen
* [ ] Plattformabhängige Window-Funktionalität sauber kapseln
* [ ] Architektur so vorbereiten, dass später weitere Window Backends möglich sind

---

# 🎮 TKE.Graphics

### Grundarchitektur

* [ ] `TKE.Graphics` als vollständig backend-unabhängige API definieren
* [ ] Vulkan nicht als Grundlage der Engine-API verwenden
* [ ] Graphics-API ausschließlich über TKE-Abstraktionen konsumieren
* [ ] Verantwortlichkeiten zwischen Graphics API und Engine Graphics System definieren
* [ ] Vulkan und später DX12 als austauschbare Backends behandeln

### Graphics Device

* [ ] `IGraphicsDevice` definieren
* [ ] Lebenszyklus von Graphics Devices definieren
* [ ] Device Creation vom konkreten Vulkan Backend trennen
* [ ] Physical Device Selection hinter einer Abstraktion kapseln
* [ ] Logical Device / Queue Management abstrahieren

### Swapchain / Presentation

* [ ] `ISwapchain` definieren
* [ ] Swapchain Lifecycle definieren
* [ ] Image Acquisition abstrahieren
* [ ] Presentation abstrahieren
* [ ] Resize / Recreate sauber definieren
* [ ] VSync / Present Mode abstrahieren
* [ ] Multi-Window-Swapchains berücksichtigen

### Frame-System

* [ ] Engine-eigene Frame-Verwaltung definieren
* [ ] Frame Number / Frame Index definieren
* [ ] Delta Time von GPU Timing trennen
* [ ] CPU Frame Timing definieren
* [ ] GPU Timing definieren
* [ ] FPS-Berechnung definieren
* [ ] Frame Pacing definieren
* [ ] Vulkan-spezifische Timing-Mechanismen nicht in die Engine-Time-Abstraktion leaken lassen

### Command System

* [ ] `ICommandBuffer` definieren
* [ ] Primary / Secondary Command Buffer fachlich abbilden
* [ ] Command Submission abstrahieren
* [ ] Queue-Abstraktion definieren
* [ ] Synchronisation abstrahieren
* [ ] Fences / Semaphores / Barriers konzeptionell einordnen

### Rendering Resources

* [ ] Buffer-Abstraktion definieren
* [ ] Texture-Abstraktion definieren
* [ ] Sampler-Abstraktion definieren
* [ ] Image/View-Abstraktionen definieren
* [ ] GPU Memory / Allocation abstrahieren
* [ ] Resource Lifetime definieren

### Rendering Pipeline

* [ ] Pipeline-Abstraktion definieren
* [ ] Shader-Abstraktion definieren
* [ ] Render Target abstrahieren
* [ ] Depth/Stencil abstrahieren
* [ ] Render Pass / Subpass-Konzept für die Engine bewerten
* [ ] Prüfen, welche Vulkan-Konzepte 1:1 abstrahiert werden sollten und welche nicht

### Backend

* [ ] `TKE.Graphics.Vulkan` als erste konkrete Implementierung aufbauen
* [ ] Vulkan-Implementierung ausschließlich gegen TKE.Graphics API entwickeln
* [ ] Vulkan-spezifische Typen aus API/Core fernhalten
* [ ] Vulkan Swapchain über `ISwapchain` implementieren
* [ ] Vulkan Command System über Engine-Abstraktionen anbinden
* [ ] Architektur auf spätere `TKE.Graphics.DX12`-Implementierung vorbereiten

### Integration

* [ ] `GraphicsModule` neu strukturieren
* [ ] `GraphicsBackendServices` überprüfen
* [ ] Graphics Context neu definieren
* [ ] Graphics Lifecycle mit Window Lifecycle abstimmen
* [ ] Graphics Lifecycle mit Engine Lifecycle abstimmen
* [ ] Multi-Window Rendering berücksichtigen
* [ ] Renderer nicht mehr direkt vom Window/EngineLoop abhängig machen

---

## 🧭 Übergeordnetes Ziel

```text
Game
 │
 ▼
TKE Engine
 │
 ├── Window System
 │    ├── Window Manager
 │    ├── Window Context
 │    └── Window Backend
 │          └── Silk.NET
 │
 ├── Input System
 │
 ├── Cursor System
 │
 ├── Graphics System
 │    └── TKE.Graphics API
 │          ├── Vulkan Backend
 │          └── DX12 Backend
 │
 ├── Time System
 │
 └── Engine Lifecycle
```

**Zielzustand:** Kein Modul soll wissen müssen, *welches konkrete Backend* darunter läuft, und weder Window noch Graphics sollen strukturell vom aktuellen `EngineLoop` abhängen.
