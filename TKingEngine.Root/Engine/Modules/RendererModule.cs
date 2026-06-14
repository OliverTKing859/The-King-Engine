using TKingEngine.Abstractions.Engine.Core.Context;
using TKingEngine.Abstractions.Engine.Core.Features;
using TKingEngine.Abstractions.Engine.Core.Loop;
using TKingEngine.Abstractions.Engine.Core.Runtime;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Core.Engine.Frame;
using TKingEngine.Infrastructure.Graphics;
using TKingEngine.Modules.Graphics.Render;
using TKingEngine.Root.Engine.Config;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    /// Pure orchestration module for the render subsystem.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="RendererModule"/> is a <b>pure orchestration layer</b>.
    /// It does not construct backends, does not access native window handles,
    /// and has no knowledge of Vulkan, OpenGL, or any Infrastructure type.
    /// </para>
    /// <para>
    /// The only responsibility of this module is:
    /// <list type="number">
    ///   <item><description>Ask the resolver for the correct <see cref="IRendererBackend"/>.</description></item>
    ///   <item><description>Wrap it in a <see cref="RenderManager"/>.</description></item>
    ///   <item><description>Register the manager into the engine loop.</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// Switching between Vulkan and OpenGL requires only changing
    /// <see cref="EngineConfig.Graphics"/> — no change in this class.
    /// </para>
    ///
    /// Layer: TKingEngine.Root → TKingEngine.Abstractions, TKingEngine.Modules.Graphic
    /// </remarks>
    public class RendererModule : IEngineFeatures, IWireableModule, IValidatableModule, IActivateableModule
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Root;
        // ═══ Logging Context
        private static readonly string      LogContext  = "RendererModule";

        // ════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════
        // ═══ Core is needed only for the logger passed to RenderManager.
        private CoreModule   core   = null!;
        // ═══ Window is needed only for Native Window.
        private WindowModule window = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        public string           Name => "Renderer";

        /// <summary>Engine logger shared with the render subsystem.</summary>
        public ILogger          Logger { get; }

        /// <summary>Active graphics backend. Available after Activate().</summary>
        public IRendererBackend Backend { get; private set; } = null!;

        /// <summary>Main render manager driving per-frame rendering.</summary>
        public RenderManager    Manager { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes the renderer module.
        /// </summary>
        /// <param name="logger">Shared engine logger.</param>
        /// <param name="resolver">
        /// Backend resolver injected by the orchestrator.
        /// Determines the correct <see cref="IRendererBackend"/> from
        /// <see cref="EngineConfig.Graphics"/> without exposing
        /// any concrete factory type to ROOT.
        /// </param>
        public RendererModule(
            ILogger logger
            )
        {
            Logger = logger;

            Logger.Debug(
                LogCategory,
                LogContext,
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
        public void Wire(
            IEngineModuleContext context
            )
        {
            Logger.Debug(
                LogCategory,
                LogContext,
                "Wire phase started"
            );

            core   = context.Get<CoreModule>();
            window = context.Get<WindowModule>();

            Logger.Info(
                LogCategory,
                LogContext,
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
            Logger.Debug(
                LogCategory,
                LogContext,
                "Validate phase started"
            );

            ArgumentNullException.ThrowIfNull(core);
            ArgumentNullException.ThrowIfNull(window);

            Logger.Info(
                LogCategory,
                LogContext,
                "Validate phase completed"
            );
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
        public void Activate(
            IEngineLoopBuilder loop
            )
        {
            Logger.Debug(
                LogCategory,
                LogContext,
                "Activate phase started"
            );

            var rendererContext = new RendererContext(
                windowHandleProvider: () => window.Manager.GetNativeHandle(),
                eventBusProvider:     () => core.EventBus,
                logger:                     Logger
                );

            IRendererBackendResolver resolver = new RendererBackendResolver(
                rendererContext,
                Logger
            );

            // ═══ Single-line backend acquisition.
            // ═══ RendererModule has no knowledge of HOW the backend is built.
            Backend = resolver.Resolve(
                EngineConfig.Graphics
            );

            // ═══ Engine-level frame lifecycle — backend-agnostic, no graphics types.
            var frameLifecycle = new EngineFrameLifecycle();

            Manager = new RenderManager(
                Backend,
                frameLifecycle,
                core.Logger
            );

            // ════════════════════════════════════════════════════════════
            // SELF-REGISTRATION (Root never sees this)
            // ════════════════════════════════════════════════════════════
            loop.RegisterInitializable(
                Manager!
            );

            loop.RegisterRenderable(
                Manager!
            );

            loop.RegisterDisposable(
                Manager!
            );

            Logger.Info(
                LogCategory,
                LogContext,
                "Activate phase completed"
            );
        }
    }
}
