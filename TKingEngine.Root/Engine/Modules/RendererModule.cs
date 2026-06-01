using TKingEngine.Abstractions.Engine.Core.Loop;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Modules;
using TKingEngine.Abstractions.Engine.Modules.Context;
using TKingEngine.Abstractions.Engine.Modules.Lifecycle;

using TKingEngine.Infrastructure.Graphics.Vulkan.VKRenderer;

using TKingEngine.Modules.Graphic.Render;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    /// Renderer engine module responsible for backend setup,
    /// render manager construction and per-frame render registration.
    /// </summary>
    /// <remarks>
    /// This module bridges the graphics backend with the internal engine render pipeline.
    /// It owns the full render lifecycle: creation, wiring, activation and render registration.
    ///
    /// Layer: TKingEngine.Root → TKingEngine.Modules.Graphic
    /// </remarks>
    public class RendererModule : IEngineModule, IWireableModule, IValidatableModule, IActivateableModule
    {
        // ════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════
        // ═══ Core module reference (time, event system, shared logger)
        private CoreModule core = null!;
        // ═══ Window module reference for native handle (no Vulkan / Silk.NET leak)
        private WindowModule window = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        public string Name => "Renderer";

        /// <summary>Engine logger shared with the render subsystem.</summary>
        public ILogger Logger { get; }

        /// <summary>Graphics backend used for the actual frame rendering.</summary>
        public IRendererBackend Backend { get; private set; } = null!;

        /// <summary>Main render manager driving per-frame rendering.</summary>
        public RenderManager Manager { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>Initializes the renderer module with its shared engine logger.</summary>
        public RendererModule(ILogger logger)
        {
            Logger = logger;

            Logger.Debug(
                $"ROOT:{Name}", 
                "RendererModule constructed"
            );
        }
        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Resolves dependencies from the module context and constructs
        /// the renderer backend and render manager.
        /// </summary>
        /// <remarks>
        /// This phase does not interact with the GPU or the render loop.
        /// It only prepares internal structures and connects dependencies.
        /// </remarks>
        public void Wire(IEngineModuleContext context)
        {
            Logger.Debug($"ROOT:{Name}", "Wire phase started");

            core   = context.Get<CoreModule>();
            window = context.Get<WindowModule>();

            Logger.Info(
                $"ROOT:{Name}",
                "Wire phase completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Validates that all required render subsystems have been
        /// correctly initialized during the Wire phase.
        /// </summary>
        /// <remarks>
        /// This ensures the module is in a safe state before activation.
        /// Any missing dependency indicates a broken bootstrap sequence.
        /// </remarks>
        public void Validate()
        {
            Logger.Debug($"ROOT:{Name}", "Validate phase started");

            ArgumentNullException.ThrowIfNull(core);
            ArgumentNullException.ThrowIfNull(window);

            Logger.Info($"ROOT:{Name}", "Validate phase completed");
        }

        // ════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Activates the render manager and registers render hooks
        /// into the engine loop.
        /// </summary>
        /// <remarks>
        /// This phase connects the render manager to the engine lifecycle
        /// and makes it participate in the per-frame render phase.
        /// </remarks>
        public void Activate(IEngineLoopBuilder loop)
        {
            Logger.Debug($"ROOT:{Name}", "Activate phase started");

            IRendererBackendFactory factory = new VulkanRendererBackendFactory(
                () => core.EventBus
            );

            Backend = factory.Create(
                new RendererConfig(),
                window.NativeHandle,
                core.Logger
            );

            Manager = new RenderManager(Backend, core.Logger);

            // ════════════════════════════════════════════════════════════
            // SELF-REGISTRATION (Root never sees this)
            // ════════════════════════════════════════════════════════════
            loop.RegisterInitializable(Manager!);
            loop.RegisterRenderable(Manager!);
            loop.RegisterDisposable(Manager!);

            Logger.Info($"ROOT:{Name}", "Activate phase completed");
        }
    }
}
