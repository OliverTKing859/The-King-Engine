using TKingEngine.API.Core.Event;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Composition.Context.Modules;
using TKingEngine.Composition.Context.Services;
using TKingEngine.Composition.Lifecycle;
using TKingEngine.Composition.Registry.Runtime;

using TKingEngine.Infrastructure.Graphics.Backend;
using TKingEngine.Infrastructure.Graphics.Backend.Services;

using TKingEngine.Internal.Composition.Module;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Window;

using TKingEngine.Modules.Graphics.Manager;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     🖥️ <b>Graphics subsystem module</b> orchestrating graphics backend construction,
    ///     dependency wiring, backend activation, runtime registration, and disposal.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Coordinates the graphics subsystem across the module lifecycle by
    ///         resolving the required window context and graphics backend services,
    ///         constructing the corresponding renderer manager, and resolving the
    ///         configured graphics backend.
    ///     </para>
    ///
    ///     <para>
    ///         The lifecycle proceeds through the module phases:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="Build"/></term>
    ///                 <description>🏗️ <i>Creates the <see cref="RendererManager"/> and connects its initialization,
    ///                 frame rendering, and disposal operations to the active <see cref="IGraphicsBackend"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Config"/></term>
    ///                 <description>🛠️ <i>No configuration operation is performed during this phase;
    ///                 graphics settings are consumed during <see cref="Activate"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Wire"/></term>
    ///                 <description>🔌 <i>Resolves the required <see cref="WindowModule"/> and <see cref="IGraphicsBackendServices"/> from
    ///                 the composition contexts and stores the resulting dependencies.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Validate"/></term>
    ///                 <description>✅ <i>Verifies that the required graphics backend services
    ///                 and <see cref="RendererManager"/> have been initialized.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Activate"/></term>
    ///                 <description>🚀 <i>Creates the graphics backend resolver using the wired window context,
    ///                 resolves the configured <see cref="IGraphicsBackend"/>, and assigns it as the active backend.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Runtime"/></term>
    ///                 <description>🔁 <i>Registers the <see cref="RendererManager"/> for initialization and
    ///                 render execution through the <see cref="IRuntimeRegistry"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///                 <description>🧹 <i>Disposes the <see cref="RendererManager"/> and clears
    ///                 the active backend and manager references.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes and interfaces:</i>
    ///         <seealso cref="RendererManager"/>
    ///         <seealso cref="IGraphicsBackend"/>
    ///         <seealso cref="IGraphicsBackendServices"/>
    ///         <seealso cref="IWindowContext"/>
    ///         <seealso cref="WindowModule"/>
    ///         <seealso cref="IEventBus"/>
    ///         <seealso cref="IRuntimeRegistry"/>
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
        /// <summary>🖨️ <i>Logger instance used for graphics module lifecycle diagnostics.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging category assigned to the module.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>🧭 <i>Logging context identifying this graphics module.</i></summary>
        private static readonly string      LogContext  = "GraphicsModule";

        /// <summary>📡 <i>Engine-wide event bus used during graphics backend resolution.</i></summary>
        private readonly IEventBus      eventBus;
        /// <summary>🪟 <i>Window context providing the native window handle required by the graphics backend.</i></summary>
        private          IWindowContext window = null!;

        /// <summary>
        ///     🖥️ <i>Graphics backend settings identifying the concrete graphics implementation
        ///     to be resolved during <see cref="Activate"/>.</i>
        /// </summary>
        private readonly GraphicsSettings graphicsSettings;

        /// <summary>🏭 <i>Graphics backend service factory resolved during the <see cref="Wire"/> phase.</i></summary>
        private IGraphicsBackendServices backendServices = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string           Name => "Renderer";

        /// <summary>🛠️ <i>Currently resolved graphics backend.</i></summary>
        /// <remarks>
        ///     The backend is assigned during <see cref="Activate"/>.
        /// </remarks>
        public IGraphicsBackend Backend { get; private set; } = null!;

        /// <summary>🧠 Render manager responsible for render lifecycle and per-frame execution.</summary>
        public RendererManager  Manager { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="GraphicsModule"/> class.
        /// </summary>
        /// <param name="logger">🖨️ <i>Shared engine logger used for lifecycle diagnostics.</i></param>
        /// <param name="eventBus">📡 <i>Engine-wide event bus used by graphics backend composition.</i></param>
        public GraphicsModule(
            ILogger          logger,
            IEventBus        eventBus,
            GraphicsSettings graphicsSettings
            )
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(eventBus);
            ArgumentNullException.ThrowIfNull(graphicsSettings);

            this.logger           = logger;
            this.eventBus         = eventBus;
            this.graphicsSettings = graphicsSettings;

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
        ///     🏗️ Creates the <see cref="RendererManager"/> and connects it to the
        ///     currently resolved graphics backend lifecycle operations.
        ///
        ///     <para>
        ///         Backend initialization, frame rendering, and disposal are delegated
        ///         to the corresponding <see cref="IGraphicsBackend"/> operations.
        ///     </para>
        /// </remarks>
        public void Build()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Build started"
            );

            Manager = new RendererManager(
                initialize: () => Backend.Initialize(),
                render: frame  => Backend.RenderFrame(frame),
                dispose: ()    => Backend.Dispose(),
                logger: logger
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🛠️ No configuration is applied during this lifecycle phase.
        ///     Graphics settings are consumed during <see cref="Activate"/>.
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
        ///     🔌 Resolves the required window context and graphics backend services
        ///     from the composition contexts.
        ///
        ///     <para>
        ///         No graphics backend is resolved or initialized during this phase.
        ///     </para>
        /// </remarks>
        /// <param name="context">🧩 <i>Module composition context used to resolve the window module.</i></param>
        /// <param name="services">🧷 <i>Service composition context used to resolve graphics backend services.</i></param>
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
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🔍 Validates the required graphics composition dependencies and
        ///     render manager before activation.
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        ///     Thrown if the graphics backend services or render manager have not
        ///     been initialized.
        /// </exception>
        public void Validate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Validate graphics module"
            );
            if (window is null)
                throw new InvalidOperationException(
                    "Graphics window dependency is not initialized."
            );

            if (backendServices is null)
                throw new InvalidOperationException(
                    "Graphics backend services are not initialized."
            );

            if (Manager is null)
                throw new InvalidOperationException(
                    "Graphics manager is not initialized."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🚀 Creates the graphics backend resolver using the wired window context,
        ///     resolves the configured <see cref="IGraphicsBackend"/>, and assigns it
        ///     as the active <see cref="Backend"/>.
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
            
            Backend = resolver.Resolve(graphicsSettings);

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
        ///     🔁 Registers the <see cref="RendererManager"/> with the runtime registry
        ///     for initialization and render execution.
        /// </remarks>
        /// <param name="registry">📚 <i>Runtime registry receiving the graphics lifecycle registrations.</i></param>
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
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🧹 Disposes the <see cref="RendererManager"/> and clears the references
        ///     to the render manager and active graphics backend.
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
