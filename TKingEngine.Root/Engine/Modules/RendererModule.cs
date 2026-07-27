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
    ///                 <term><see cref="IRendererBackendResolver"/></term>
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
    ///         ⛔ Main-Thread <b>ONLY</b>.
    ///     </para>
    ///
    ///     <para>
    ///         🖥️ <i>Related classes:</i>
    ///         <seealso cref="IRendererBackend"/>
    ///         <seealso cref="IRendererBackendServices"/>
    ///         <seealso cref="RenderManager"/>
    ///         <seealso cref="EngineFrameCycle"/>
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

        /// <summary>⏱️ <i>Core timing service used for total elapsed time tracking.</i></summary>
        private readonly ITime      time;
        /// <summary>⏳ <i>Fixed time step provider used for deterministic physics and logic ticks.</i></summary>
        private readonly IFixedTime fixedTime;
        /// <summary>📊 <i>Frame timing information provider used for delta time rendering calculations.</i></summary>
        private readonly IFrameTime frameTime;

        /// <summary>🏭 <i>Backend service factory resolved during Wire phase and consumed in Activate phase.</i></summary>
        private IRendererBackendServices backendServices = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🪟 <i>Wired dependency providing native window handle access for swapchain binding.</i></summary>
        private WindowModule window = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string           Name => "Renderer";

        /// <summary>🛠️ Active graphics renderer backend instance. Available after the <see cref="Activate"/> phase.</summary>
        public IRendererBackend Backend { get; private set; } = null!;

        /// <summary>🧠 Main render manager driving per-frame rendering and lifecycle execution.</summary>
        public RenderManager    Manager { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="RendererModule"/> class
        ///     with essential system logging, messaging, and time-tracking services.
        /// </summary>
        /// <param name="logger">🖨️ <i>Shared engine logging instance for diagnostic output.</i></param>
        /// <param name="eventBus">📡 <i>Global event bus instance for system event processing.</i></param>
        /// <param name="time">⏱️ <i>High-resolution engine timing service.</i></param>
        /// <param name="fixedTime">⏳ <i>Fixed update interval time tracking provider.</i></param>
        /// <param name="frameTime">📊 <i>Per-frame delta time and performance measurement provider.</i></param>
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
                "Build skipped"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Intentionally skipped. Renderer configuration is deferred to the <see cref="Activate"/> phase
        ///     where parameters are read directly from <see cref="EngineConfig.Graphics"/>.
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
        ///     Resolves the required <see cref="WindowModule"/> and <see cref="IRendererBackendServices"/> from
        ///     composition context and service providers. GPU resources are not yet allocated.
        /// </remarks>
        /// <param name="context">🧩 <i>Shared module context used for resolving peer module dependencies.</i></param>
        /// <param name="services">🧷 <i>Shared service container providing backend service resolution.</i></param>
        public void Wire(
            IModuleContext  context,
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
            backendServices =
                services.Get<IRendererBackendServices>();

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

            ArgumentNullException.ThrowIfNull(window);
            ArgumentNullException.ThrowIfNull(backendServices);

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
        ///     resolves the concrete <see cref="IRendererBackend"/>, constructs the <see cref="EngineFrameCycle"/>,
        ///     and initializes the core <see cref="RenderManager"/>.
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
                eventBusProvider:     eventBus,
                logger:               logger
            );
            
            Backend = resolver.Resolve(EngineConfig.Graphics);

            // ═══ Engine-level frame lifecycle — backend-agnostic, no graphics types.
            var frameLifecycle = new EngineFrameCycle(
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

        // ════════════════════════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Registers <see cref="Manager"/> as an initializable and render-executable target inside the
        ///     <see cref="IRuntimeRegistry"/> pipeline.
        /// </remarks>
        /// <param name="registry">📚 <i>Central runtime registry for hooking render execution stages.</i></param>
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
            registry.RegisterInitializable(Manager!);

            // ═══ Register render pipeline execution
            registry.RegisterRender(Manager!);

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
