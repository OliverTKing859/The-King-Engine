using Create_your_Adventure.Source.KingsEngine.Camera;
using Create_your_Adventure.Source.KingsEngine.Core.Events;
using Create_your_Adventure.Source.KingsEngine.Input;
using Create_your_Adventure.Source.KingsEngine.Mesh;
using Create_your_Adventure.Source.KingsEngine.Render;
using Create_your_Adventure.Source.KingsEngine.Shader;
using Create_your_Adventure.Source.KingsEngine.Texture;
using Create_your_Adventure.Source.KingsEngine.Time;
using Create_your_Adventure.Source.KingsEngine.Window;

namespace Create_your_Adventure.Source.KingsEngine.Core
{
    // ══════════════════════════════════════════════════
    // BOOTSTRAPPER — single place where engine objects are wired
    // ══════════════════════════════════════════════════
    public static class Bootstrapper
    {
        public static EngineContext CreateSystems()
        {
            // ══════════════════════════════════════════════════
            // TIER 0 — No dependencies (roots)
            // ══════════════════════════════════════════════════
            var time = new TimeManager();
            var window = new WindowManager();

            // ══════════════════════════════════════════════════
            // TIER 1 — Depend on WindowManager only
            // ══════════════════════════════════════════════════
            var renderer = new RendererManager(window);
            var shader = new ShaderManager(window);
            var texture = new TextureManager(window);
            var mesh = new MeshManager(window);
            var input = new InputManager(window);

            // ══════════════════════════════════════════════════
            // EVENT SYSTEM
            // ══════════════════════════════════════════════════
            var eventBus = new EventBus();

            // ══════════════════════════════════════════════════
            // TIER 2 — Multiple dependencies
            // ══════════════════════════════════════════════════
            var playerController = new PlayerController(input, eventBus);
            var camera = new CameraManager(window, eventBus);

            // ══════════════════════════════════════════════════
            // ENGINE LIFECYCLE — Pipeline stages
            // ══════════════════════════════════════════════════
            var lifecycle = new EngineLifecycle();

            // ═══ Update stage: PlayerController → Camera
            lifecycle.RegisterUpdate(playerController);
            lifecycle.RegisterUpdate(camera);

            // ═══ Dispose: LIFO (reverse registration order)
            lifecycle.RegisterDisposable(input);
            lifecycle.RegisterDisposable(mesh);
            lifecycle.RegisterDisposable(texture);
            lifecycle.RegisterDisposable(shader);
            lifecycle.RegisterDisposable(renderer);
            lifecycle.RegisterDisposable(window);

            return new EngineContext
            {
                Window    = window,
                Time      = time,
                Renderer  = renderer,
                Shader    = shader,
                Texture   = texture,
                Mesh      = mesh,
                Input     = input,
                Player    = playerController,
                Camera    = camera,
                Lifecycle = lifecycle,
                Events    = eventBus,

                // ═══ IInitializable — called during OnLoad (order matters)
                Initializables = [renderer, shader, texture, mesh, input]
            };
        }
    }
}