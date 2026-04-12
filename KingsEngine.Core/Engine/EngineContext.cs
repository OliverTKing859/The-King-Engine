

namespace Create_your_Adventure.Source.KingsEngine.Core
{
    // ══════════════════════════════════════════════════
    // ENGINE CONTEXT — holds only engine manager references
    // ══════════════════════════════════════════════════
    public sealed class EngineContext
    {
        public required WindowManager Window { get; init; }
        public required TimeManager Time { get; init; }
        public required RendererManager Renderer { get; init; }
        public required ShaderManager Shader { get; init; }
        public required TextureManager Texture { get; init; }
        public required MeshManager Mesh { get; init; }
        public required InputManager Input { get; init; }
        public required CameraManager Camera { get; init; }
        public required PlayerController Player { get; init; }

        // ═══ Engine lifecycle pipeline
        public required EngineLifecycle Lifecycle { get; init; }

        // ═══ Event system
        public required IEventBus Events { get; init; }

        // ═══ Granular lifecycle lists (ordered)
        public List<IInitializable> Initializables { get; init; } = [];
    }
}
