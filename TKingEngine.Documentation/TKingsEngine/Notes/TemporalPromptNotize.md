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
- `AssetLoader`
- `OpenGLRenderContext`
- `OpenGLShaderProgram`
- `OpenGLVertexBuffer`
- `OpenGLIndexBuffer`
- `OpenGLTexture2D`
- `OpenGLTextureAtlas`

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


`InputState` hat aktuell 64-Bit, könnte an hand der Inputanzahl kritisch werden.

`InputAnalyzer` Advanced Combo system

`InputBinding` `Serialize` Data-driven Input System (JSON / config / editor)

`InputConstant` LongThreshold als Konfigurierbarkeit und nicht Global statisch

`InputAction` - AxisStarted → Stick bewegt sich aus Deadzone raus
              - AxisStopped → Stick zurück in Deadzone
              - AxisChanged → laufende Bewegung