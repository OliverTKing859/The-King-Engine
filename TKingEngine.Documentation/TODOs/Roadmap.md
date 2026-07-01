🧱 Phase 2 – Window & Platform Layer stabilisieren

Ziel: Window-System wird reine Plattform-Abstraktion.

Aufgaben:
WindowModule strikt trennen (keine Engine-Logik)
Cursor als Teil des Input-State behandeln (nicht Window-Feature)
Native Handles nur über Context/Provider weitergeben
GLFW / alternative Backends vorbereiten (aber noch nicht implementieren)
Ergebnis:

✔ Window = Surface Layer
✔ Input = einzige Interaktionsquelle
✔ Plattform kann ersetzt werden ohne Engine-Änderung

DOKUMENTATION NICHT VERGESSEN!!!!!

🎮 Phase 3 – Renderer Architektur (Vulkan Core)

Ziel: Vulkan als echtes Backend-System einführen.

Aufgaben:
VulkanBackend initialisieren:
Device
Swapchain
RenderPass
CommandBuffers
RendererBackendContext stabilisieren (wie Input Context Pattern)
RendererBackendResolver + Factory sauber trennen (oder vereinheitlichen)
First Triangle / First Frame Pipeline
Ergebnis:

✔ erster Vulkan Render Output
✔ Renderer vollständig modular
✔ Backend austauschbar (OpenGL optional später)

🧠 Phase 4 – Render Pipeline Struktur

Ziel: Engine bekommt echte Grafik-Pipeline-Struktur.

Aufgaben:
Pipeline System (Shader + States)
Material System vorbereiten
Descriptor Management
RenderGraph (optional später)
Ergebnis:

✔ strukturierter Rendering-Flow
✔ keine “direct draw calls” mehr im Engine Code

📦 Phase 5 – Asset System Einführung

Ziel: Ressourcen werden Engine-kontrolliert, nicht API-getrieben.

Aufgaben:
AssetLoader System (CPU → GPU Pipeline)
Texture Manager
Mesh Import System
Shader Compilation Pipeline
Resource Cache
Ergebnis:

✔ Assets sind Engine-Objekte
✔ GPU Ressourcen sind abstrahiert
✔ kein direkter Vulkan/OpenGL Zugriff im Game Code

🚀 Phase 6 – Integration & Stabilisierung

Ziel: Engine wird “spielbar”.

Aufgaben:
Input → Gameplay Binding Layer
Renderer → Scene Integration
Asset → Runtime Streaming optional
Performance Optimierung
Ergebnis:

✔ erste echte Engine Runtime
✔ stabile Update/Render Loop
✔ skalierbare Architektur für Indie Games