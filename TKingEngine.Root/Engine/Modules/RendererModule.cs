using TKingEngine.Abstractions.Core.Event;
using TKingEngine.Abstractions.Core.Time;
using TKingEngine.Abstractions.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Infrastructure.Logger;

using TKingEngine.Composition.Context;
using TKingEngine.Composition.Lifecycle;
using TKingEngine.Composition.Registry.Runtime;
using TKingEngine.Composition.Services;

using TKingEngine.Core.Frame;

using TKingEngine.Modules.Graphics.Render;

using TKingEngine.Root.Engine.Config;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     ⚙️ Pure orchestration module for the render subsystem.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         RendererModule is a pure orchestration layer.
    ///         It does not construct backends, does not access native window handles,
    ///         and has no knowledge of graphics APIs such as Vulkan or OpenGL.
    ///     </para>
    ///     
    ///     <para>
    ///         Responsibility is strictly limited to:
    ///     </para>
    ///     
    ///     <list type="number">
    ///         <item>
    ///             Resolve the correct <see cref="IRendererBackend"/> via services.
    ///         </item>
    ///         <item>
    ///             Wrap backend into a <see cref="RenderManager"/>.
    ///         </item>
    ///         <item>
    ///             Register runtime systems via <see cref="IRuntimeRegistry"/>.
    ///         </item>
    ///         <item>
    ///             Dispose owned resources during shutdown.
    ///         </item>
    ///     </list>
    ///     
    ///     <para>
    ///         Graphics backend switching is fully data-driven via
    ///         <see cref="EngineConfig.Graphics"/> without code changes.
    ///     </para>
    /// </remarks>
    internal class RendererModule :
        IModule,
        IBuildableModule,
        IConfigurableModule,
        IWireableModule,
        IValidatableModule,
        IActivatableModule,
        IRuntimeableModule,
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
        private readonly        IEventBus   eventBus;

        private readonly ITime      time;
        private readonly IFixedTime fixedTime;
        private readonly IFrameTime frameTime;

        // ═══ Backend service factory — stored in Wire(), consumed in Activate().
        private IRendererBackendServices backendServices = null!;

        // ════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════
        // ═══ Window is needed only for Native Window.
        private WindowModule window = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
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
            ILogger    logger,
            IEventBus  eventBus,
            ITime      time,
            IFixedTime fixedTime,
            IFrameTime frameTime
            )
        {
            this.logger   = logger;
            this.eventBus = eventBus;

            this.time      = time;
            this.fixedTime = fixedTime;
            this.frameTime = frameTime;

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
        /// <remarks>
        ///     Build phase is intentionally empty for the renderer module,
        ///     as no GPU or backend initialization is allowed at this stage.
        /// </remarks>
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
        /// <remarks>
        ///     No configuration is required at this stage.
        ///     Renderer configuration is fully handled during Activate phase
        ///     via EngineConfig.Graphics.
        /// </remarks>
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
        /// <inheritdoc />
        /// <remarks>
        ///     Resolves required engine modules from the composition context.
        ///     This phase does not allocate GPU resources or initialize rendering.
        /// </remarks>
        public void Wire(
            IModuleContext context,
            IModuleServices services
            )
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
            );

            // ═══ Resolves window module from composition context (required for native handle access)
            window =
                context.Get<WindowModule>();

            // ═══ Resolve renderer backend service from composition container
            backendServices
                = services.Get<IRendererBackendServices>();

            logger.Info(
                LogCategory,
                LogContext,
                "Wire completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Ensures that all required dependencies (such as WindowModule)
        ///     have been resolved successfully during Wire phase.
        /// </remarks>
        public void Validate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Validate started"
            );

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
        /// <inheritdoc />
        /// <remarks>
        ///     Renderer backend is resolved through IRendererBackendServices.
        ///     RenderManager is constructed after backend resolution.
        ///     
        ///     This phase performs no loop registration or frame execution.
        ///     Those responsibilities are handled in Runtime phase.
        /// </remarks>
        public void Activate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Activate started"
            );

            // ═══ Build the resolver now that the native window handle is ready.
            var resolver = backendServices.CreateResolver(
                windowHandleProvider: window.Facade.GetNativeHandle(),
                eventBusProvider: eventBus,
                logger: logger
            );
            
            Backend = resolver.Resolve(
                EngineConfig.Graphics
            );

            // ═══ Engine-level frame lifecycle — backend-agnostic, no graphics types.
            var frameLifecycle
                = new EngineFrameCycle(
                    time,
                    fixedTime,
                    frameTime
            );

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
        /// <inheritdoc />
        /// <remarks>
        ///     Registers RenderManager into the engine runtime pipeline.
        ///     This includes initialization and per-frame render execution hooks.
        /// </remarks>
        public void Runtime(
            IRuntimeRegistry registry
            )
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Runtime started"
            );

            // ═══ Register initialization stage (backend-independent lifecycle hook)
            registry.RegisterInitializable(
                Manager!
            );

            // ═══ Register render pipeline execution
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
        /// <inheritdoc />
        /// <remarks>
        ///     Releases renderer-specific resources including RenderManager.
        ///     Backend cleanup is handled transitively by the backend implementation.
        /// </remarks>
        public void Dispose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

            Manager?.Dispose();
            Manager = null!;
            Backend = null!;

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }
    }
}
