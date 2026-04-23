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
- `Mathematics`
- `Geometry`
- `IWindow`
- `OpenGLSettings`
- `SilkNetWindow`
- `IFixedTime`
- `ITime`
- `ITickable`
- `IPostTickable`
- `IPreTickable`
- `IRenderable`
- `GamepadAxis`
- `IInputDevice`
- `KeyboardDevice`
- `MouseDevice`
- `GamepadDevice`
- `GamepadAxisConverter`
- `InputDeviceType`
- `InputChord`
- `InputToken`

### Core
- `WindowManager`
- `TimeManager`
- `EventBus`
- `EngineContext`
- `EngineLoop`
- `EngineLifecycle`
- `TKingEngine`

### Infra
- `AssetLoader`
- `OpenGLRenderContext`
- `OpenGLShaderProgram`
- `OpenGLVertexBuffer`
- `OpenGLIndexBuffer`
- `OpenGLTexture2D`
- `OpenGLTextureAtlas`
- `SilkMappingExtensions`
- `Bootstrapper`
- `SilkNetWindow`

### Modules
- `InputState`
- `InputConstants`
- `InputAnalyzer`
- `GamepadAxisBinding`
- `GamepadButtonBinding`
- `KeyBinding`
- `MouseButtonBinding`
- `InputAction`
- `InputBinding`
- `InputRegistry`
- `InputManager`

## Fehlen Summarys / Kommentare überarbeitet werden

- `ConsoleLogger`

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