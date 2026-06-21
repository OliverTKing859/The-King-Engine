using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Composition.Context;
using TKingEngine.Composition.Lifecycle;
using TKingEngine.Composition.Registry;
using TKingEngine.Core.Engine.Frame;
using TKingEngine.Core.Events;
using TKingEngine.Infrastructure.Graphics;

using TKingEngine.Modules.Graphics.Render;

using TKingEngine.Root.Engine.Config;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     Pure orchestration module for the render subsystem.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="RendererModule"/> is a <b>pure orchestration layer</b>.
    ///         It does not construct backends, does not access native window handles,
    ///         and has no knowledge of Vulkan, OpenGL, or any Infrastructure type.
    ///     </para>
    ///     <para>
    ///         The only responsibility of this module is:
    ///             <list type="number">
    ///                <item><description>Ask the resolver for the correct <see cref="IRendererBackend"/>.</description></item>
    ///                <item><description>Wrap it in a <see cref="RenderManager"/>.</description></item>
    ///                <item><description>Declare the manager to the runtime registry.</description></item>
    ///                <item><description>Dispose owned resources during shutdown.</description></item>
    ///            </list>
    ///         </para>
    ///     <para>
    ///         Switching between Vulkan and OpenGL requires only changing
    ///         <see cref="EngineConfig.Graphics"/> — no change in this class.
    ///     </para>
    ///
    ///     Layer: TKingEngine.Root → TKingEngine.Abstractions, TKingEngine.Modules.Graphic
    /// </remarks>
    internal class RendererModule :
        IModule,
        IBuildableModule,
        IConfigurableModule,
        IWireableModule,
        IValidatableModule,
        IActivatableModule,
        IRuntimeModule,
        IDisposableModule
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Root;
        // ═══ Logging Context
        private static readonly string      LogContext  = "RendererModule";

        // ═══ Engine EventBus
        private readonly IEventBus eventBus;


        // ═══ Engine-global module system — injected by EngineOrchestrator (composition root)
        private readonly IModuleRegistry moduleRegistry;

        private readonly Func<IRuntimeRegistry> runtimeRegistryProvider;

        // ════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════
        // ═══ Resolved from the engine module context during Wire phase
        private IModuleContext moduleContext = null!;

        // ═══ Window is needed only for Native Window.
        private WindowModule window = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        public string           Name => "Renderer";


        /// <summary>Active graphics backend. Available after Activate().</summary>
        public IRendererBackend Backend { get; private set; } = null!;

        /// <summary>Main render manager driving per-frame rendering.</summary>
        public RenderManager    Manager { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes the renderer module.
        /// </summary>
        /// <param name="logger">Shared engine logger.</param>
        public RendererModule(
            ILogger                logger,
            IModuleRegistry        moduleRegistry,
            Func<IRuntimeRegistry> runtimeRegistryProvider,
            IEventBus              eventBus
            )
        {
            this.logger                  = logger;
            this.moduleRegistry          = moduleRegistry;
            this.runtimeRegistryProvider = runtimeRegistryProvider;
            this.eventBus                = eventBus;

            logger.Debug(
                LogCategory,
                LogContext,
                "RendererModule constructed"
            );
        }
        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Build()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Build skipped"
            );
        }

        // ════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Config()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Config skipped"
            );
        }

        // ════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Resolves dependencies from the module context and constructs
        ///     the renderer backend and render manager.
        /// </summary>
        /// <remarks>
        ///     This phase does not interact with the GPU or the render loop.
        ///     It only prepares internal structures and connects dependencies.
        /// </remarks>
        public void Wire(
            IModuleContext context
            )
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
            );

            // ═══ Store context reference for forwarding to backend resolver in Activate
            moduleContext = context;

            window = context.Get<WindowModule>();

            logger.Info(
                LogCategory,
                LogContext,
                "Wire completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Validates that all required render subsystems have been
        ///     correctly initialized during the Wire phase.
        /// </summary>
        /// <remarks>
        ///     This ensures the module is in a safe state before activation.
        ///     Any missing dependency indicates a broken bootstrap sequence.
        /// </remarks>
        public void Validate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Validate started"
            );

            ArgumentNullException.ThrowIfNull(moduleContext);
            ArgumentNullException.ThrowIfNull(window);

            logger.Info(
                LogCategory,
                LogContext,
                "Validate completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Activates the renderer backend and constructs the render manager.
        /// </summary>
        /// <remarks>
        ///     This phase resolves the backend via the resolver and instantiates
        ///     the <see cref="RenderManager"/>. Loop registration is handled
        ///     separately in <see cref="Runtime"/>.
        /// </remarks>
        public void Activate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Activate started"
            );

            var rendererContext = new RendererContext(
                windowHandleProvider: () => window.Manager.GetNativeHandle(),
                eventBusProvider:     () => eventBus,
                moduleContext:        moduleContext,
                moduleRegistry:       moduleRegistry,
                runtimeRegistry:      runtimeRegistryProvider(),
                logger:               logger
                );

            IRendererBackendResolver resolver = new RendererBackendResolver(
                rendererContext,
                logger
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
                logger
            );

            logger.Info(
                LogCategory,
                LogContext,
                "Activate completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Registers the render manager's runtime systems into the engine
        ///     lifecycle pipeline via the centralized <see cref="IRuntimeRegistry"/>.
        /// </summary>
        /// <remarks>
        ///     Modules must not call <c>EngineLoopBuilder</c> directly.
        ///     All registrations are routed through the orchestrator-owned registry.
        /// </remarks>
        /// <param name="registry">
        ///     The runtime registry provided exclusively by the orchestrator.
        /// </param>
        public void Runtime(
            IRuntimeRegistry registry
            )
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Runtime started"
            );

            registry.RegisterInitializable(
                Manager!
            );

            registry.RegisterRender(
                Manager!
            );

            logger.Info(
                LogCategory,
                LogContext,
                "Runtime completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Releases all resources owned by this module.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Called by the orchestrator in reverse registration order
        ///         during engine shutdown.
        ///     </para>
        ///     <para>
        ///         The module is solely responsible for cleaning up its owned
        ///         graphics resources, including the backend and render manager.
        ///     </para>
        /// </remarks>
        public void Dispose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

            Manager?.Dispose();

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }
    }
}
