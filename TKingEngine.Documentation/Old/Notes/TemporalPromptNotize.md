# Optimierung der Architektur der TKingEngine

## Was gemacht werden sollte

### Problem 1: ChunkChoord

- ChunkCoord muss Abstrahiert werden.
- Aktuell IChunkChoord wurde erstellt hat aber keine Funktion

### Problem 2: MeshManager ist nicht generisch sondern Voxelartig

- MeshManager ist für das Meshen zuständig
- Lösung: VoxelMeshBuilder unter CyA

### Problem 3: IRenderContext hat keine Verweise

## Summarys / Kommentare fehlen / Consolelogger

### Abstraction
- `IAssetLoader`
- `Geometry`

### Core

### Infra

### Modules

## Tausch

        /// <summary>
        /// Gets or initializes whether to create an OpenGL debug context.
        /// Debug contexts provide additional error checking and validation, useful during development.
        /// Should be disabled in release builds for better performance.
        /// Default: true in DEBUG builds, false otherwise.
        /// </summary>
#if DEBUG
        public bool DebugContext { get; init; } = true;
#else
        public bool DebugContext { get; init; } = false;
#endif

---

`InputAnalyzer` Advanced Combo system

`InputBinding` `Serialize` Data-driven Input System (JSON / config / editor)

`InputConstant` LongThreshold als Konfigurierbarkeit und nicht Global statisch

`InputActionMap` - PushContext = „lege neuen Input-Layer oben drauf“
                 - PopContext = „entferne obersten Layer“
                 - Stack = automatisches State-Management

⚠️ ENGINE LOOP hat ein Bug im OnUpdate

🧱 Phase 1 — Architektur stabilisieren (PFLICHT vor Grafik)

Das ist genau dein aktueller Schmerzpunkt.

1.1 Window Ownership fixen

Ziel: Kein direkter Zugriff Renderer → SilkNetWindow

✔ WindowModule:

besitzt IWindow
besitzt INativeWindowHandle
stellt sie bereit über Context/Core

✔ Core:

hält WindowContext

❌ Entfernen:

Renderer ruft NICHT mehr Window.GetNativeHandle()
`RendererModule`

---

1.2 NativeHandle Pipeline sauber machen

Aktuell Problem:

Renderer zieht Handle indirekt aus Infrastructure

✔ Ziel:

SilkNetWindow
   ↓
WindowModule.NativeHandle
   ↓
CoreContext
   ↓
RendererModule

👉 Renderer kennt nur:

context.Window.NativeHandle

`SilkNetWindow` -> `WindowManager`

---

1.3 Backend Selection EINHEITLICH

Aktuell:

Window nutzt BackendSettings ✔
Renderer ignoriert das ❌

✔ Ziel:

EngineConfig.GraphicsBackend
   ↓
CoreContext
   ↓
RendererFactory (entscheidet Vulkan/OpenGL)

`RendererFactory` - `initialSize` ist nicht einheitlich zu SilkNetWindow, doppelte Auflösung Hardcoded
`RendererModule`

---

1.4 Renderer darf NICHT entscheiden

❌ Entfernen:

new VulkanRendererBackendFactory()

✔ ersetzen durch:

factory.Create(core.GraphicsBackend)

---

2.1 Render Lifecycle definieren

Du brauchst eine klare Pipeline:

Frame
 ├── BeginFrame
 ├── AcquireImage
 ├── RecordCommands
 ├── Submit
 ├── Present
 └── EndFrame

👉 Genau das ist dein Vulkan Code schon – aber jetzt standardisieren

---

2.2 RenderManager wird “Frame Owner”

RenderManager:

darf Renderer aufrufen
darf Backend NICHT konfigurieren

---

2.3 Frames in Flight sauber machen

Du hast es schon halb:

✔ Fence
✔ Semaphore
✔ ImageIndex

👉 nächster Schritt:

explizit FrameContext
FrameContext
 - ImageIndex
 - DeltaTime
 - FrameId
🧪 Phase 3 — Minimal Rendering Target (kein Engine-Overkill)

Jetzt kommt der wichtigste Schritt:

---

3.0 Ziel: EIN Dreieck

Nicht Engine. Nicht Architektur.

Nur:

“Ich sehe ein Dreieck auf dem Bildschirm”

Anforderungen:

✔ Swapchain funktioniert
✔ RenderPass funktioniert
✔ Pipeline existiert
✔ Vertex Buffer existiert
✔ Shader geladen

Pipeline Schritt:

---

3.1 Shader System (minimal)
Vertex Shader
Fragment Shader

---

3.2 Graphics Pipeline
Input Assembly
Rasterizer
Viewport
Color Blend

---

3.3 Vertex Buffer

Hardcoded erstmal:

(Vector2, Color)

---

3.4 Draw Call
vkCmdBindPipeline
vkCmdBindVertexBuffer
vkCmdDraw(3)
⚙️ Phase 4 — Render-System sauber integrieren

Jetzt erst Integration:

---

4.1 Renderer wird Event-basiert
Window → events
Core → dispatches frame
Renderer → reacts

---

4.2 Renderer bekommt FrameContext

Kein global state mehr.

---

🧼 Phase 5 — Logging + Debug-System modernisieren

Erst NACHDEM Rendering stabil ist.

---

5.1 Logging Levels:
TRACE → per-frame spam
DEBUG → system steps
INFO → lifecycle
WARN → recoverable
ERROR → crash

---

5.2 Frame Logging:
[Frame:12][VULKAN][TRACE] AcquireImage

---

🚀 Phase 6 — Performance & Multithreading (später!)

Jetzt erst:

Job System
Render Thread
Command Buffer parallelization
Asset streaming