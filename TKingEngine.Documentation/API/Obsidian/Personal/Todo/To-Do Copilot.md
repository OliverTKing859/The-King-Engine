
# 1. Current Architecture

Projekt- und Referenzlage
Aktuell ist die Schichtung nicht sauber nur nach Engine-Bedeutung organisiert.
Wesentliche csproj-Abhängigkeiten:
•	TKingEngine.API → TKingEngine.Mathematics
•	TKingEngine.Internal → API, Mathematics
•	TKingEngine.Composition → API, Internal
•	TKingEngine.Core → API, Composition, Internal
•	TKingEngine.Modules → API, Graphics, Internal
•	TKingEngine.Infrastructure → Composition, Graphics, Internal
•	TKingEngine.Graphics → API, Composition, Internal, Mathematics
•	TKingEngine.Root → praktisch alles
Auffällig:
•	TKingEngine.Graphics hängt nach oben von Composition ab.
•	TKingEngine.Infrastructure.Window hängt von Graphics ab.
•	Window kennt dadurch bereits konkrete Graphics-Settings-Typen.
•	Root enthält die Modulklassen, während Modules primär Manager/Facades/Helper enthält.
Modulaufbau
Relevante Module liegen aktuell in TKingEngine.Root\Engine\Modules\...:
•	WindowModule
•	GraphicsModule
•	ShaderModule
•	AssetsModule
•	RendererModule
Hilfsklassen liegen in TKingEngine.Modules.
Aktueller Lifecycle
EngineBootstrap registriert die Module in dieser Reihenfolge:
1.	WindowModule
2.	InputModule
3.	CursorModule
4.	GraphicsModule
5.	ShaderModule
6.	AssetsModule
7.	RendererModule
Danach:
•	Build
•	Config
•	Service-Registrierung
•	Wire
•	Validate
Zur Laufzeit:
•	bei window.Loaded:
•	Activate
•	Runtime
•	game.LoadServices(...)
•	EngineLoop.OnLoad() ruft anschließend Lifecycle.InitializeAll()
Aktuelle Graphics-Komposition
GraphicsModule macht heute Folgendes:
•	Build():
•	erstellt GraphicsManager
•	erstellt GraphicsFacade
•	Wire():
•	holt WindowModule.Context
•	holt WindowModule.Window
•	holt ShaderModule.Registry
•	holt IGraphicsBackendServices
•	hängt IShaderBinarySource an GraphicsBackendBinding
•	Activate():
•	liest Native-Window-Handle aus IWindowContext
•	baut GraphicsSurfaceInfo
•	erstellt via IGraphicsBackendServices → IGraphicsBackendResolver das Backend
•	hängt Backend + InitialExtent an GraphicsBackendBinding
•	Runtime():
•	registriert GraphicsManager als IInitializable
Aktueller Shader-Flow
Heutiger Fluss:
AssetsFacade.Load\<IShader>(path)
→ ShaderLoader.Load(path)
→ ShaderStageResolver
→ lädt .spv per IAssetLoader
→ erzeugt TKE.Graphics.Data.ShaderBinary
→ registriert in ShaderRegistry
Dann später:
GraphicsManager.Initialize()
→ GraphicsBackendBinding.PrepareBackend()
→ RequireStage(Vertex/Fragment)
→ backend.SubmitShaders(vertex, fragment)
→ backend.Initialize()
Aktueller Render-Flow
Aktuell:
Window.Rendered
→ EngineLoop.OnRender()
→ erzeugt FrameContext
→ EngineLifecycle.Render(frameContext)
→ RendererManager.Render(FrameContext)
→ konvertiert zu GraphicsFrame
→ GraphicsManager.Render(GraphicsFrame)
→ bei Größenänderung backend.Resize(...)
→ backend.RenderFrame(GraphicsFrame)
→ VulkanContext.Render(GraphicsFrame)
→ ignoriert GraphicsFrame praktisch
→ VulkanRenderer.RenderFrame()
→ bindet Pipeline
→ bindet VulkanScene.TriangleMesh.VertexBuffer
→ vkCmdDraw
Vulkan-Layer heute
VulkanBackend
•	hält GraphicsSurfaceInfo
•	nimmt ShaderBinary direkt entgegen
•	baut VulkanContext
VulkanContext
•	ist faktisch die Vulkan-Composition-Root
•	baut:
•	Device/Instance
•	Surface
•	Swapchain
•	Command-Pool/-Buffer
•	Synchronisation
•	ShaderModule
•	GraphicsPipeline
•	VulkanScene
•	VulkanRenderer
VulkanScene
•	enthält Demo-Dreieck
•	erzeugt Vertex[]
•	erzeugt VulkanVertexBuffer
•	erzeugt VulkanMesh
VulkanRenderer
•	führt kompletten Acquire/Record/Submit/Present-Flow aus
•	kennt Pipeline und Szene direkt
•	zeichnet Testgeometrie direkt
 
# 2. Current Problems

Architekturverletzungen

1.	TKE.Graphics abstrahiert aktuell nicht primär Engine-GPU-Konzepte, sondern teilweise den aktuellen Vulkan-Startpfad.
2.	IGraphicsBackend ist zu hochrangig und zu monolithisch:
•	SubmitShaders(...)
•	Initialize()
•	RenderFrame(...)
•	Resize(...)
3.	RendererManager ist kein Renderer, sondern nur ein FrameContext → GraphicsFrame-Adapter.
4.	GraphicsManager ist aktuell eher Backend-Lifecycle + Resize-Gate + Monolith-Dispatcher.
5.	Window ist unnötig mit Graphics gekoppelt:
•	SilkNetWindowDevice schaltet anhand von OpenGLSettings / VulkanSettings
•	Infrastructure referenziert Graphics
TKE.Graphics.Data ist ein Sammelcontainer
Aktuelle Typen und Einordnung:
Typ	Aktuelle Lage	Eigentliche Domäne
GraphicsExtent	Graphics.Data	gemeinsame Graphics-Primitiv / Presentation
GraphicsSurfaceInfo	Graphics.Data	Presentation-Boundary
GraphicsNativeWindowHandle	Graphics.Data	Window/Presentation-Boundary
GraphicsFrame	Graphics.Data	Renderer-/Runtime-Domäne
ShaderBinary	Graphics.Data	Shader-Domäne
ShaderStage	Graphics.Data	Shader-Domäne
Vertex	Graphics.Data	Mesh-/VertexLayout-/Demo-Domäne
Besonders problematisch:
•	ShaderModule, ShaderLoader, ShaderRegistry hängen von TKE.Graphics.Data.ShaderBinary und ShaderStage ab.
•	Vertex ist kein allgemeines Graphics-Datum, sondern ein konkretes Mesh-/Layout-Modell.
•	GraphicsFrame ist kein GPU-Ressourcenvertrag.
Shader-System ist falsch geschnitten
•	Shader-Domäne hängt von Graphics-Datentypen ab.
•	Vulkan konsumiert direkt ShaderBinary.
•	Shader-Laden ist implizit vom Assetsystem und Event-Reihenfolge abhängig.
•	Es wurde keine klare Trennung gefunden zwischen:
•	Shader-Asset
•	kompiliertem Shader-Artefakt
•	GPU-Shader-Modul
Renderer-System ist noch nicht vorhanden
Heute entscheidet der Renderer nicht:
•	was gezeichnet wird,
•	wann gezeichnet wird,
•	warum gezeichnet wird.
Das tut faktisch Vulkan selbst über VulkanScene + VulkanRenderer.
Vulkan enthält Engine-Verantwortung
•	VulkanScene besitzt Testszene.
•	VulkanGraphicsPipeline kennt direkt VulkanVertexDescription auf Basis des globalen Vertex.
•	VulkanRenderer kennt implizit die einzige Geometrie.
•	VulkanContext.Render(GraphicsFrame) ignoriert den eigentlichen Renderer-Input fast vollständig.
Fehlende/noch nicht vorhandene Zielbausteine
Im untersuchten Stand wurden keine separaten Implementierungen für gefunden:
•	MeshModule.cs
•	TextureModule.cs
•	MaterialModule.cs
•	OpenGLBackend.cs
•	D3D12Backend.cs
•	eigenständiger ShaderCompiler.cs
Praktisch ist der lauffähige Pfad derzeit: Window + Assets + Shader + Graphics + Vulkan + Renderer-Adapter.
 
# 3. Target Architecture
Zielbild
TKE.Graphics soll die engine-relevanten GPU-Fähigkeiten definieren, nicht den Frame selbst rendern.
Empfohlene Struktur:

```txt
TKE.Graphics
├── Primitives
│   └── GraphicsExtent2D
│
├── Device
│   ├── GraphicsDevice
│   ├── GraphicsAdapter
│   └── GraphicsCapabilities
│
├── Presentation
│   ├── PresentationDescription
│   ├── GraphicsSurface
│   └── GraphicsPresenter
│
├── Resources
│   ├── GraphicsBuffer
│   ├── GraphicsImage
│   ├── GraphicsImageView
│   ├── GraphicsSampler
│   └── GraphicsShaderModule
│
├── Pipeline
│   ├── GraphicsPipeline
│   ├── GraphicsPipelineDescription
│   └── GraphicsVertexLayout
│
├── Binding
│   ├── GraphicsResourceLayout
│   ├── GraphicsResourceSet
│   └── GraphicsBinding
│
├── Commands
│   ├── GraphicsCommandEncoder
│   ├── GraphicsRenderEncoder
│   └── GraphicsSubmission
│
└── Backend
    ├── IGraphicsBackend
    ├── IGraphicsBackendFactory
    └── IGraphicsBackendResolver
```

Wichtige Anpassung gegenüber dem Vorschlag
Ich empfehle zusätzlich Primitives statt GraphicsExtent unter Presentation, weil dieselbe Größe später auch für:
•	Images
•	Render Targets
•	Textures
•	Viewports
benötigt wird.
Grundregeln
•	ShaderStage, CompiledShaderArtifact gehören in Shader.
•	Vertex, MeshData, IndexData, VertexLayoutDescription gehören in Mesh.
•	GraphicsFrame entfällt.
•	GraphicsDevice erzeugt GPU-Objekte.
•	Renderer erzeugt Commands.
•	Backend übersetzt nur.
 
# 4. Responsibility Matrix
A. Was ist TKE.Graphics?
Ist:
•	GPU-Infrastruktur-Schicht der Engine
•	Definition von GPU-Ressourcen, Pipelines, Bindings, Commands, Presentation
•	Heimat der Backend-Verträge
•	Grenze zwischen Engine-Domäne und API-spezifischer Implementierung
Ist ausdrücklich nicht:
•	Game-/Scene-Logik
•	Asset-Domäne
•	Shader-Asset-System
•	Mesh-Asset-System
•	Material-Logik
•	Render-Entscheidungslogik
•	Demo-Szene
B. Was ist GraphicsManager?
Empfehlung: behalten, aber stark neu zuschneiden.
Rolle künftig:
•	Lifecycle-Manager
•	Composition Adapter
•	Service Entry Point für das Graphics-Modul
•	optionale kleine Facade auf GraphicsDevice + GraphicsPresenter
Nicht:
•	Renderer
•	Frame-Dispatcher
•	Shader-Vorbereitungs-Binder
Also: GraphicsManager bleibt, aber als Besitzer von:
•	aktivem Backend
•	GraphicsDevice
•	GraphicsSurface
•	GraphicsPresenter
C. Was ist GraphicsDevice?
Ja, es sollte der zentrale Zugriffspunkt für GPU-Ressourcen sein.
Es darf erzeugen:
•	GraphicsBuffer
•	GraphicsImage
•	GraphicsImageView
•	GraphicsSampler
•	GraphicsShaderModule
•	GraphicsPipeline
•	GraphicsResourceLayout
•	GraphicsResourceSet
•	GraphicsCommandEncoder
Nicht seine Verantwortung:
•	Shader-Asset-Kompilierung
•	Scene Traversal
•	Sortierung
•	Material-Selektion
•	Present-Timing-Policy
D. Was ist IGraphicsBackend?
IGraphicsBackend sollte nicht dauerhaft einen RenderFrame()-Flow besitzen.
Stattdessen:
•	Backend stellt Fähigkeiten bereit
•	TKE.Graphics ruft diese Fähigkeiten auf
•	Renderer produziert Commands
•	Graphics submittet/presentiert
RenderFrame() ist eine Legacy-Form, die entfernt werden sollte.
E. Wie funktioniert Backend-Abstraktion?

```txt
Engine-Domain
  Shader / Mesh / Texture / Material / Renderer
        ↓
TKE.Graphics
  GraphicsDevice / Resources / Pipeline / Commands / Presentation
        ↓
Backend
  VulkanBackend / OpenGLBackend / D3D12Backend
        ↓
Silk.NET / Native API
```

Prinzip:
•	obere Schichten sprechen nur Engine- oder Graphics-Konzepte
•	Backend mappt:
•	GraphicsBuffer → VulkanBuffer
•	GraphicsShaderModule → VulkanShaderModule
•	GraphicsPresenter → VkSwapchain-basierter Presenter
F. Wie kommunizieren Module mit Graphics?
Zielabhängigkeiten:
•	ShaderModule → erstellt/verwaltet CompiledShaderArtifact; nutzt GraphicsDevice, um daraus GraphicsShaderModule zu machen
•	MeshModule → hält CPU-Meshdaten; nutzt GraphicsDevice für GraphicsBuffer
•	TextureModule → hält CPU-Bilddaten; nutzt GraphicsDevice für GraphicsImage/GraphicsSampler
•	MaterialModule → verknüpft Shader + Parameter + Texturen; nutzt Graphics-Binding-Typen
•	RendererModule → nutzt GraphicsCommandEncoder, GraphicsRenderEncoder, GraphicsPresenter
•	WindowModule → liefert nur Native-Handle + Resize/Events; keine GPU-Ressourcen
G. Logische vs. GPU-Objekte
Beispiele:

```txt
Shader
  ↓
CompiledShaderArtifact
  ↓
GraphicsShaderModule
  ↓
VulkanShaderModule
  ↓
VkShaderModule
```

```txt
Mesh
  ↓
MeshGpuUpload / MeshBufferSet
  ↓
GraphicsBuffer
  ↓
VulkanBuffer
  ↓
VkBuffer
```

```txt
Texture
  ↓
TextureAsset / TextureData
  ↓
GraphicsImage
  ↓
VulkanImage
  ↓
VkImage
```

H. Presentation
Zielpfad:

```txt
Window
  ↓
PresentationDescription
  ↓
GraphicsSurface
  ↓
GraphicsPresenter
  ↓
Backend
  ↓
Swapchain / Present Mechanism
```

Wichtig:
•	Window besitzt keine Swapchain
•	GraphicsPresenter besitzt Presentation-Ressourcen
•	Resize invalidiert/rekonfiguriert Presenter, nicht Window
 
# 5. Dependency Graph
Current

```txt
Root
 ├─ WindowModule -> Infrastructure.Window -> GraphicsSettings/Graphics project
 ├─ GraphicsModule -> Modules.Graphics + Graphics + WindowModule + ShaderModule
 ├─ ShaderModule -> Modules.Shader -> Graphics.Data
 ├─ AssetsModule -> ShaderModule
 └─ RendererModule -> GraphicsModule

RendererManager -> GraphicsFrame -> GraphicsManager -> IGraphicsBackend
GraphicsManager -> VulkanBackend -> VulkanContext -> VulkanRenderer/VulkanScene
```

Target

```txt
Root
 ├─ WindowModule
 ├─ GraphicsModule
 ├─ ShaderModule
 ├─ MeshModule
 ├─ TextureModule
 ├─ MaterialModule
 └─ RendererModule

Shader/Mesh/Texture/Material/Renderer
   -> TKE.Graphics

GraphicsModule
   -> WindowModule (nur NativeHandle/Surface-Infos)
   -> BackendResolver/Factory

Backend
   -> Silk.NET / Native API
```

Gewünschte Referenzbereinigung
Soll verschwinden oder reduziert werden:
•	TKingEngine.Graphics → TKingEngine.Composition
•	TKingEngine.Infrastructure → TKingEngine.Graphics für Window-spezifische API-Wahl
•	TKingEngine.Modules.Shader → TKingEngine.Graphics.Data
 
# 6. GPU Resource Model
CPU-/Engine-Seite
•	ShaderAsset
•	CompiledShaderArtifact
•	MeshData
•	TextureData
•	MaterialDefinition
Graphics-Seite
•	GraphicsShaderModule
•	GraphicsBuffer
•	GraphicsImage
•	GraphicsSampler
•	GraphicsPipeline
•	GraphicsResourceLayout
•	GraphicsResourceSet
Backend-Seite
•	VulkanShaderModule
•	VulkanBuffer
•	VulkanImage
•	VulkanSampler
•	VulkanPipeline
•	VkDescriptorSetLayout / VkDescriptorSet
Ownership
Empfohlen:
•	Module besitzen logische Engine-Objekte
•	GraphicsDevice besitzt GPU-Objekte oder deren Root-Owner
•	GraphicsPresenter besitzt Swapchain/Presentation-Ressourcen
•	Backend-spezifische Wrapper besitzen Native-Handles
•	GraphicsManager besitzt GraphicsDevice + GraphicsPresenter + GraphicsSurface
 
# 7. Backend Model
Empfohlenes Modell
IGraphicsBackend wird von einem "render this frame"-Backend zu einem "provide GPU services"-Backend.
Beispielhafte Verantwortungen:
•	Adapter/Device auswählen
•	Surface aus PresentationDescription erzeugen
•	Device erzeugen
•	Presenter erzeugen
•	Graphics-Ressourcen erzeugen
•	Commands submitten
•	Present ausführen
Was im Backend bleibt
•	API-spezifische Synchronisation
•	Swapchain-Details
•	Queue-Details
•	Pipeline-Übersetzung
•	Native-Handle-Erzeugung/Freigabe
Was aus dem Backend heraus muss
•	Demo-Szene
•	Test-Dreieck
•	Render-Entscheidungen
•	Asset-Domänen
•	FrameContext-Interpretation
 
# 8. Module Communication
Current
•	WindowModule erstellt Window schon in Wire()
•	GraphicsModule liest Window-Native-Handle in Activate()
•	GraphicsModule hängt ShaderRegistry an GraphicsBackendBinding
•	AssetsModule registriert ShaderLoader.Load
•	RendererModule hängt GraphicsManager als Sink an
Target
ShaderModule
•	besitzt Shader-Assets, Stages, kompilierte Artefakte
•	liefert CompiledShaderArtifact
•	optional Cache/Registry
MeshModule
•	besitzt CPU-Meshdaten + Layout-Beschreibung
•	stößt Upload über GraphicsDevice an
•	erhält MeshGpuHandle/GraphicsBuffer-Referenzen
TextureModule
•	besitzt Bilddaten und Texture-Beschreibung
•	stößt Upload über GraphicsDevice an
MaterialModule
•	kennt Shader-Referenzen, Parameter, Texture-Slots
•	mappt diese auf GraphicsResourceLayout + GraphicsResourceSet
RendererModule
•	konsumiert Scene-/Camera-/Material-/Mesh-Daten
•	erzeugt Draw-Aufträge
•	zeichnet via GraphicsCommandEncoder
WindowModule
•	stellt nur Window-Lifecycle und Native-Infos bereit
•	meldet Resize
•	besitzt keine GPU-Objekte
 
# 9. Detailed Migration Phases
Phase 1 – Architekturgrenzen festziehen
•	Ziel: Zuständigkeiten final benennen, Legacy-Verträge einfrieren.
•	Betroffene Projekte: Root, Graphics, Modules, Infrastructure, Internal
•	Betroffene Klassen: GraphicsModule, GraphicsManager, IGraphicsBackend, GraphicsBackendBinding, RendererManager
•	Neue Strukturen: keine Implementierung, nur Zielverträge/Namespaces definieren
•	Abhängigkeiten: Soll-Ziel für Referenzabbau festlegen
•	Datenfluss: dokumentierter Soll-Flow statt implizitem Backend-Flow
•	Ownership: GraphicsManager als Owner von Device/Presenter festlegen
•	Risiken: Halbherzige Doppelarchitektur
•	Validierung: schriftlicher Architektur-Blueprint
•	Migration: keine Codeänderung, nur Planfreigabe
Phase 2 – TKE.Graphics Blueprint einführen
•	Ziel: Namespace-/Ordnerstruktur ohne Data-Sammelbereich definieren
•	Betroffene Projekte: Graphics
•	Betroffene Klassen: TKE.Graphics.Data.*
•	Neue Strukturen: Primitives, Presentation, Resources, Pipeline, Binding, Commands
•	Abhängigkeiten: Graphics soll langfristig nicht mehr Composition kennen
•	Datenfluss: künftig Domain → Graphics → Backend
•	Ownership: unverändert
•	Risiken: falsche Namenswahl
•	Validierung: jede Klasse hat genau eine klare Domäne
•	Migration: neue Struktur parallel aufbauen, alte Typen vorübergehend adaptieren
Phase 3 – Graphics.Data auflösen
•	Ziel: Typen aus Data fachlich sauber verteilen
•	Betroffene Projekte: Graphics, Modules, Root
•	Betroffene Klassen: GraphicsExtent, GraphicsSurfaceInfo, GraphicsNativeWindowHandle, GraphicsFrame, ShaderBinary, ShaderStage, Vertex
•	Neue Strukturen:
•	GraphicsExtent2D
•	PresentationDescription
•	Shader-Domänentypen
•	Mesh-Domänentypen
•	Abhängigkeiten: Modules.Shader verliert Abhängigkeit zu Graphics.Data
•	Datenfluss: Window liefert PresentationDescription, Renderer kein GraphicsFrame mehr
•	Ownership: unverändert
•	Risiken: breite Refactor-Kaskade
•	Validierung: kein produktiver Typ mehr unter TKE.Graphics.Data
•	Migration: zuerst Typen duplizieren, dann Konsumenten umhängen, dann Alt-Typen entfernen
Phase 4 – Shader-Domäne entkoppeln
•	Ziel: Shader sind eigene Engine-Domäne
•	Betroffene Projekte: Modules, Graphics, Root, evtl. Internal
•	Betroffene Klassen: ShaderLoader, ShaderRegistry, ShaderAsset, IShaderBinarySource, GraphicsBackendBinding
•	Neue Strukturen:
•	ShaderStage
•	CompiledShaderArtifact
•	ICompiledShaderSource
•	Abhängigkeiten: Shader hängt nicht mehr von Graphics
•	Datenfluss: ShaderLoader → CompiledShaderArtifact → ShaderRegistry
•	Ownership: ShaderModule besitzt Artefakte/Cache
•	Risiken: Backend erwartet vorerst noch SPIR-V
•	Validierung: Vulkan konsumiert nur Graphics/GPU-Shadermodule, nicht Shader-Assets
•	Migration: Artefakte zunächst Vulkan-first modellieren, aber im Shader-Modul halten
Phase 5 – GraphicsDevice + Backend-Verträge
•	Ziel: IGraphicsBackend vom Monolithen zum Fähigkeitsanbieter umbauen
•	Betroffene Projekte: Graphics, Modules, Root
•	Betroffene Klassen: IGraphicsBackend, IGraphicsBackendResolver, GraphicsBackendServices, GraphicsManager
•	Neue Strukturen:
•	GraphicsDevice
•	IGraphicsBackendFactory
•	Device-/Presenter-Erzeugungsverträge
•	Abhängigkeiten: GraphicsBackendBinding wird obsolet
•	Datenfluss: GraphicsManager.Initialize() → Resolver/Factory → Device + Presenter
•	Ownership: GraphicsManager besitzt Backend-rootnahe Objekte
•	Risiken: zu Vulkan-förmiger Vertrag
•	Validierung: kein RenderFrame() mehr im Kernvertrag
•	Migration: Adapter-Schicht für Vulkan vorübergehend zulassen
Phase 6 – Presentation sauber schneiden
•	Ziel: Window/Presentation trennen
•	Betroffene Projekte: Graphics, Infrastructure, Root, Internal
•	Betroffene Klassen: WindowModule, SilkNetWindowBackend, SilkNetWindowDevice, GraphicsModule, VulkanBackend
•	Neue Strukturen:
•	PresentationDescription
•	GraphicsSurface
•	GraphicsPresenter
•	Abhängigkeiten: Window verliert direkte Graphics-Implementierungskenntnis
•	Datenfluss: Native Handle → PresentationDescription → Surface → Presenter
•	Ownership: GraphicsPresenter besitzt Swapchain
•	Risiken: Toolkit-spezifische API-Hints
•	Validierung: Window besitzt keine Swapchain-Ressourcen
•	Migration: erst Surface/Presenter abstrahieren, dann Window-API-Kopplung reduzieren
Phase 7 – Vulkan an TKE.Graphics anschließen
•	Ziel: Vulkan erfüllt neue Graphics-Verträge
•	Betroffene Projekte: Graphics
•	Betroffene Klassen: VulkanBackend, VulkanContext, VulkanSurface, VulkanGraphicsPipeline, VulkanShaderBinary
•	Neue Strukturen: Vulkan-spezifische Implementierungen von GraphicsDevice, GraphicsPresenter, GraphicsBuffer, GraphicsShaderModule
•	Abhängigkeiten: nur Backend intern auf Vulkan/Silk.NET
•	Datenfluss: GraphicsDevice.Create*() → Vulkan-Objekte
•	Ownership: Vulkan-Wrapper besitzen jeweilige Vk* Handles
•	Risiken: zu große Kontextklasse
•	Validierung: Vulkan kennt keine Engine-Szene mehr
•	Migration: VulkanContext schrittweise in Device/Presenter/Factories aufteilen
Phase 8 – Mesh-GPU-Modell einführen
•	Ziel: Demo-Geometrie aus Vulkan entfernen
•	Betroffene Projekte: Modules, Graphics, Root
•	Betroffene Klassen: VulkanScene, VulkanMesh, VulkanVertexBuffer, VulkanVertexDescription
•	Neue Strukturen:
•	MeshData
•	MeshVertexLayout
•	MeshGpuResource oder MeshBufferSet
•	Abhängigkeiten: Mesh → Graphics, nicht Vulkan
•	Datenfluss: Mesh-CPU-Daten → GraphicsBuffer
•	Ownership: MeshModule besitzt logisch, Graphics besitzt GPU-Ressourcen
•	Risiken: VertexLayout zu früh fest verdrahten
•	Validierung: kein Test-Dreieck mehr in Vulkan
•	Migration: zuerst Uploadpfad, dann VulkanScene entfernen
Phase 9 – Texture + Material + Binding
•	Ziel: Ressourcenbindung engine-gerecht modellieren
•	Betroffene Projekte: Modules, Graphics
•	Betroffene Klassen: derzeit primär neu
•	Neue Strukturen:
•	TextureData
•	GraphicsImage
•	GraphicsSampler
•	MaterialDefinition
•	GraphicsResourceLayout
•	GraphicsResourceSet
•	Abhängigkeiten: Material hängt von Shader/Texture, nicht von Vulkan
•	Datenfluss: Material-Parameter → Binding-Set → Pipeline-Nutzung
•	Ownership: Material logisch im Modul, GPU-Bindings in Graphics
•	Risiken: Descriptor-Set-Denken dominiert Design
•	Validierung: Material kennt keine VkDescriptorSet
•	Migration: zunächst minimaler Bindingsatz für aktuelle Demo
Phase 10 – Renderer zu echtem Renderer umbauen
•	Ziel: RendererManager wird vom Adapter zum Render-System
•	Betroffene Projekte: Modules, Graphics, Core, Root
•	Betroffene Klassen: RendererManager, GraphicsManager, GraphicsFrame
•	Neue Strukturen:
•	RenderQueue / RenderList
•	RenderPassContext
•	Nutzung von GraphicsCommandEncoder / GraphicsRenderEncoder
•	Abhängigkeiten: Renderer → Graphics Commands/Pipeline
•	Datenfluss: FrameContext → Render-Entscheidung → Command Recording
•	Ownership: Renderer besitzt keine GPU-Handles direkt, nur Referenzen
•	Risiken: temporär doppelte Renderpfade
•	Validierung: Renderer ruft nicht mehr backend.RenderFrame()
•	Migration: alten Sink-Adapter übergangsweise parallel halten
Phase 11 – Legacy entfernen und Referenzen bereinigen
•	Ziel: alte Monolithpfade abschalten
•	Betroffene Projekte: alle betroffenen TKE-Projekte
•	Betroffene Klassen: GraphicsBackendBinding, GraphicsFrame, VulkanScene, alte Data-Typen, direkter RenderFrame-Flow
•	Neue Strukturen: keine
•	Abhängigkeiten: endgültige Soll-Schichtung herstellen
•	Datenfluss: nur noch Domain → Graphics → Backend
•	Ownership: final konsistent
•	Risiken: vergessene Altpfade
•	Validierung: Build, Vulkan-Start, Resize, Render, Dispose
•	Migration: erst nach funktionalem Ersatz löschen
 
# 10. Risks
1.	Event-Reihenfolge
•	aktueller Shader-Initialisierungspfad ist implizit
•	darf in der Migration nicht versehentlich brechen
2.	Zu frühe API-Abstraktion
•	Gefahr, Vulkan/OpenGL/D3D12 künstlich gleichzumachen
3.	Zu späte Renderer-Trennung
•	wenn Vulkan noch länger die Draw-Logik hält, bleibt das Kernproblem bestehen
4.	Referenzzyklen
•	besonders zwischen Window, Graphics, Infrastructure, Modules
5.	Lifetime/Dispose
•	Presenter/Surface/Device-Reihenfolge muss sauber definiert werden
6.	Shader-Artefakt-Format
•	Vulkan will SPIR-V, D3D12 eher DXIL, OpenGL eher Source/anderes Modell
 
# 11. Validation Strategy
Architektonisch
•	Kein produktiver Typ mehr in TKE.Graphics.Data
•	ShaderModule referenziert keine Graphics-Datentypen
•	RendererModule ruft kein Backend-RenderFrame() mehr
•	VulkanScene existiert nicht mehr als Engine-Szene
Build-seitig
•	Solution Build erfolgreich
•	Projekt-Referenzen entsprechen Zielschichtung
•	keine unnötige Infrastructure -> Graphics-Kopplung über Window-API-Typen
Laufzeit-seitig
•	Window startet
•	Graphics initialisiert Device + Presenter
•	Resize recreatet nur Presentation-Ressourcen
•	Renderpfad zeichnet über Renderer → Graphics Commands
•	Shutdown räumt Device/Presenter/Backend sauber auf
 
# 12. Open Decisions
1.	Wo liegen Backend-spezifische Settings?
•	aktuell teils in Graphics
•	für saubere Schichtung eher nach Internal/Config verschieben
2.	Wie generisch ist CompiledShaderArtifact?
•	nur SPIR-V zuerst
•	oder Multi-Target-Container von Anfang an
3.	Bleibt der Name GraphicsManager?
•	technisch okay
•	alternativ später GraphicsRuntime klarer
4.	Wo liegt GraphicsExtent2D?
•	Empfehlung: TKE.Graphics.Primitives
•	nicht in Presentation
5.	Öffentliche IGraphics-API
•	aktuell leer
•	sollte nicht das interne Architekturdesign erzwingen
 
# 13. Final Recommended Order
1.	Architekturgrenzen festlegen
2.	TKE.Graphics-Blueprint definieren
3.	Graphics.Data fachlich zerlegen
4.	Shader-Domäne entkoppeln
5.	GraphicsDevice + neue Backend-Verträge einführen
6.	Presentation sauber schneiden
7.	Vulkan auf neue Graphics-Verträge mappen
8.	Mesh-GPU-Modell einführen
9.	Texture/Material/Binding ergänzen
10.	Renderer in echten Command-basierten Renderer umbauen
11.	Legacy-Strukturen entfernen
12.	Referenzen und Lifetimes final bereinigen
 
Einschätzung
Ja, die geplante Architektur ist mit der TKE-Philosophie konsistent — wenn TKE.Graphics wirklich als Beschreibung der benötigten GPU-Fähigkeiten verstanden wird und nicht als verkappte Vulkan-/API-Abstraktion.
Die zentrale Bedingung lautet:
•	Shader, Mesh, Texture, Material, Renderer bleiben Engine-Domänen
•	TKE.Graphics beschreibt nur GPU-Infrastruktur
•	Backends implementieren diese GPU-Infrastruktur
•	API-Typen steigen nicht nach oben
Antwort auf die Schlussfrage
Was ist TKE.Graphics nach dieser Architektur eigentlich?
TKE.Graphics ist dann die interne GPU-Systemsprache der Engine:
•	nicht Spiel-Logik
•	nicht Renderer-Logik
•	nicht Shader-Asset-Logik
•	nicht Vulkan-Abstraktionsbibliothek
sondern:
•	der Vertrag für GPU-Geräte
•	der Vertrag für GPU-Ressourcen
•	der Vertrag für Pipelines, Bindings und Commands
•	der Vertrag für Presentation
•	die Grenze, an der Engine-Bedeutung in GPU-Ausführung übersetzt wird
