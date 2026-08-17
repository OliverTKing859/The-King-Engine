using TKingEngine.API.Core.Event;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Composition.Context.Modules;
using TKingEngine.Composition.Context.Services;
using TKingEngine.Composition.Lifecycle;
using TKingEngine.Composition.Registry.Runtime;

using TKingEngine.Infrastructure.Graphics.Backend;
using TKingEngine.Infrastructure.Graphics.Backend.Resolver;
using TKingEngine.Infrastructure.Graphics.Backend.Services;

using TKingEngine.Internal.Composition.Module;
using TKingEngine.Internal.Window;

using TKingEngine.Modules.Graphics.Manager;

using TKingEngine.Root.Engine.Config;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     🖥️ Pure orchestration module responsible for managing the <b>render subsystem lifecycle</b>,
    ///     decoupling backend resolution, and wiring per-frame rendering pipeline components.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         RendererModule resolves the configured graphics backend,
    ///         creates the frame execution pipeline, and registers rendering
    ///         execution through the runtime registry.
    ///     </para>
    ///
    ///     <para>
    ///         The primary responsibilities of this module include:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="IGraphicsBackendResolver"/></term>
    ///                 <description>🛠️ <i>Resolves the configured <see cref="IRendererBackend"/> via composition services during <see cref="Activate"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RenderManager"/></term>
    ///                 <description>🧠 <i>Wraps the active backend instance inside a managed render loop controller.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="IRuntimeRegistry"/></term>
    ///                 <description>🔁 <i>Registers initialization and per-frame execution stages into the engine pipeline during <see cref="Runtime"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///                 <description>🧹 <i>Tears down and releases owned render management resources during engine shutdown.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         The module remains independent from concrete graphics APIs and
    ///         delegates rendering operations to the active backend and manager.
    ///     </para>
    ///     
    ///     <para>
    ///         GPU initialization occurs exclusively during Activate after the
    ///         window subsystem has provided the required native handle.
    ///     </para>
    ///
    ///     <para>
    ///         🖥️ <i>Related classes:</i>
    ///         <seealso cref="IGraphicsBackend"/>
    ///         <seealso cref="IGraphicsBackendServices"/>
    ///         <seealso cref="RenderManager"/>
    ///     </para>
    /// </remarks>
    internal class GraphicsModule :
        IModule,
        IBuildableModule,
        IConfigurableModule,
        IWireableModule,
        IValidatableModule,
        IActivatableModule,
        IRuntimeableModule,
        IDisposableModule
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "RendererModule";

        /// <summary>📡 <i>Engine-wide event bus for dispatching graphics lifecycle events.</i></summary>
        private readonly        IEventBus   eventBus;
        /// <summary>🪟 <i>Providing native window handle.</i></summary>
        private IWindowContext window = null!;

        /// <summary>🏭 <i>Backend service factory resolved during Wire phase and consumed in Activate phase.</i></summary>
        private IGraphicsBackendServices backendServices = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string           Name => "Renderer";

        /// <summary>🛠️ Active graphics renderer backend instance. Available after the <see cref="Activate"/> phase.</summary>
        public IGraphicsBackend Backend { get; private set; } = null!;

        /// <summary>🧠 Main render manager driving per-frame rendering and lifecycle execution.</summary>
        public GraphicsManager  Manager { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="GraphicsModule"/> class
        ///     with essential system logging, messaging, and time-tracking services.
        /// </summary>
        /// <param name="logger">🖨️ <i>Shared engine logging instance for diagnostic output.</i></param>
        /// <param name="eventBus">📡 <i>Global event bus instance for system event processing.</i></param>
        public GraphicsModule(
            ILogger    logger,
            IEventBus  eventBus
            )
        {
            this.logger   = logger;
            this.eventBus = eventBus;

            logger.Debug(
                LogCategory,
                LogContext,
                "RendererModule constructed"
            );
        }
        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Intentionally skipped. No GPU allocations or backend initializations are permitted at this early stage.
        /// </remarks>
        public void Build()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Build started"
            );

            Manager = new GraphicsManager(
                initialize: () => Backend.Initialize(),
                render: frame  => Backend.RenderFrame(frame),
                dispose: ()    => Backend.Dispose(),
                logger: logger
                );

            logger.Debug(
                LogCategory,
                LogContext,
                "Build completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Intentionally skipped. Renderer configuration is deferred to the <see cref="Activate"/> phase
        ///     where parameters are read directly from <see cref="EngineConfig.GraphicsSettings"/>.
        /// </remarks>
        public void Config()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Config skipped"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Resolves the required <see cref="WindowModule"/> and <see cref="IGraphicsBackendServices"/> from
        ///     composition context and service providers. GPU resources are not yet allocated.
        /// </remarks>
        /// <param name="context">🧩 <i>Shared module context used for resolving peer module dependencies.</i></param>
        /// <param name="services">🧷 <i>Shared service container providing backend service resolution.</i></param>
        public void Wire(
            IModuleContext  context,
            IServiceContext services
            )
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
            );

            var windowModule = context.Get<WindowModule>();
            
            window           = windowModule.Context;

            // ═══ Resolve renderer backend service from composition container
            backendServices = services.Get<IGraphicsBackendServices>();

            logger.Info(
                LogCategory,
                LogContext,
                "Wire completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Ensures that <see cref="WindowModule"/> was successfully resolved during the <see cref="Wire"/> phase.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Thrown if <see cref="window"/> was not wired properly.</exception>
        public void Validate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Validate started"
            );

            //ArgumentNullException.ThrowIfNull(window, nameof(window));
            ArgumentNullException.ThrowIfNull(backendServices, nameof(backendServices));
            ArgumentNullException.ThrowIfNull(Manager, nameof(Manager));

            logger.Info(
                LogCategory,
                LogContext,
                "Validate completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Instantiates the backend resolver with the native window handle from <see cref="WindowModule"/>,
        ///     resolves the concrete <see cref="IGraphicsBackend"/>, and initializes the core <see cref="RenderManager"/>.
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
                window,
                eventBus,
                logger
            );
            
            Backend = resolver.Resolve(EngineConfig.GraphicsSettings);

            logger.Info(
                LogCategory,
                LogContext,
                "Activate completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Registers <see cref="Manager"/> as an initializable and render-executable target inside the
        ///     <see cref="IRuntimeRegistry"/> pipeline.
        /// </remarks>
        /// <param name="registry">📚 <i>Central runtime registry for hooking render execution stages.</i></param>
        public void Runtime(IRuntimeRegistry registry)
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Runtime started"
            );

            // ═══ Register initialization stage (backend-independent lifecycle hook)
            registry.RegisterInitializable(Manager);

            // ═══ Register render pipeline execution
            registry.RegisterRender(Manager);

            logger.Info(
                LogCategory,
                LogContext,
                "Runtime completed"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Disposes the <see cref="RenderManager"/> and clears internal references to the backend instance.
        ///     Transitive GPU resource teardown is handled by the backend system.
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
