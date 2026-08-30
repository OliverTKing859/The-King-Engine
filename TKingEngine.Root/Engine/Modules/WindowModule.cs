using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Window;

using TKingEngine.Composition.Context.Modules;
using TKingEngine.Composition.Context.Services;
using TKingEngine.Composition.Lifecycle;
using TKingEngine.Composition.Registry.Runtime;

using TKingEngine.Infrastructure.Window.Backend;
using TKingEngine.Infrastructure.Window.Backend.Resolver;
using TKingEngine.Infrastructure.Window.Backend.Services;

using TKingEngine.Internal.Composition.Module;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Internal.Window.Context.InputContext;
using TKingEngine.Internal.Window.Settings;

using TKingEngine.Modules.Window.Context;
using TKingEngine.Modules.Window.Facade;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     🪟 <b>Window subsystem module</b> orchestrating window backend resolution,
    ///     dependency wiring, window context construction, facade creation, and disposal.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Coordinates the window subsystem across the module lifecycle by
    ///         resolving the configured <see cref="IWindowBackend"/>, creating the
    ///         corresponding <see cref="WindowContext"/> and <see cref="WindowFacade"/>,
    ///         and exposing the resulting window services to the engine.
    ///     </para>
    ///
    ///     <para>
    ///         The lifecycle proceeds through the module phases:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="Build"/></term>
    ///                 <description>🏗️ <i>No construction operation is performed during this phase
    ///                 because the window subsystem requires no early buffer allocations or pre-initialization.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Config"/></term>
    ///                 <description>🛠️ <i>No configuration operation is performed during
    ///                 this phase; window configuration is consumed during <see cref="Wire"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Wire"/></term>
    ///                 <description>🔌 <i>Resolves <see cref="IWindowBackendServices"/>,
    ///                 creates the <see cref="IWindowBackendResolver"/>, resolves the
    ///                 configured <see cref="IWindowBackend"/>, and constructs the <see cref="WindowContext"/> and <see cref="WindowFacade"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Validate"/></term>
    ///                 <description>✅ <i>Verifies that the window backend has been
    ///                 successfully resolved during <see cref="Wire"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Activate"/></term>
    ///                 <description>🚀 <i>No activation operation is performed because
    ///                 window initialization and backend setup are completed during <see cref="Wire"/>.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Runtime"/></term>
    ///                 <description>🔁 <i>No runtime registration is performed because
    ///                 window events and messaging loops are managed by the underlying window backend.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///                 <description>🧹 <i>Clears the active backend and internally cached
    ///                 native window and input context references during engine shutdown.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes and interfaces:</i>
    ///         <seealso cref="IWindowBackend"/>
    ///         <seealso cref="IWindowBackendResolver"/>
    ///         <seealso cref="IWindowBackendServices"/>
    ///         <seealso cref="IWindow"/>
    ///         <seealso cref="WindowFacade"/>
    ///         <seealso cref="WindowContext"/>
    ///         <seealso cref="IWindowInputContext"/>
    ///         <seealso cref="INativeWindowHandle"/>
    ///     </para>
    /// </remarks>
    internal sealed class WindowModule :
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
        /// <summary>🖨️ <i>Logger used for window subsystem lifecycle diagnostics.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging category assigned to the window module.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>🧭 <i>Logging context identifying this window module.</i></summary>
        private static readonly string      LogContext  = "WindowModule";

        /// <summary>
        ///     🪟 <i>Backend settings identifying the concrete window backend implementation
        ///     to be resolved during <see cref="Wire"/>.</i>
        /// </summary>
        private readonly WindowSettings   windowSettings;
        /// <summary>
        ///     ⚙️ <i>Window configuration controlling window dimensions, title, and display mode.</i>
        /// </summary>
        private readonly WindowConfig     windowConfig;

        /// <summary>
        ///     🖥️ <i>Graphics backend settings forwarded to the window backend resolver
        ///     for surface compatibility checks.</i>
        /// </summary>
        private readonly GraphicsSettings graphicsSettings;
        /// <summary>
        ///     ⚙️ <i>Graphics configuration controlling renderer options such as VSync.</i>
        /// </summary>
        private readonly GraphicsConfig   graphicsConfig;

        // ════════════════════════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🛠️ <i>Resolver strategy responsible for creating the configured window backend.</i></summary>
        private IWindowBackendResolver resolver = null!;
        
        /// <summary>🎮 <i>Lazy-cached native input context reference associated with the window subsystem.</i></summary>
        private IWindowInputContext? inputContext;
        /// <summary>🖼️ <i>Lazy-cached native window handle reference associated with the window subsystem.</i></summary>
        private INativeWindowHandle? nativeHandle;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string         Name => "Window";

        /// <summary>
        ///     🪟 <i>Unified window facade bridging the active native window instance
        ///     with higher-level engine modules.</i>
        /// </summary>
        /// <remarks>
        ///     The facade is created during <see cref="Wire"/> from the resolved
        ///     <see cref="IWindowBackend"/>.
        /// </remarks>
        public WindowFacade   Facade  { get; private set; } = null!;
        /// <summary>
        ///     🪟 <i>Window context exposing the window-related context supplied by
        ///     the active <see cref="IWindowBackend"/>.</i>
        /// </summary>
        /// <remarks>
        ///     The context is created during <see cref="Wire"/> from the backend's
        ///     window context.
        /// </remarks>
        public WindowContext  Context { get; private set; } = null!;

        /// <summary>
        ///     🛠️ <i>Active window backend instance resolved during the
        ///     <see cref="Wire"/> phase.</i>
        /// </summary>
        public IWindowBackend Backend { get; private set; } = null!;
        /// <summary>
        ///     🪟 <i>Low-level window interface exposed through the active
        ///     <see cref="WindowFacade"/>.</i>
        /// </summary>
        /// <remarks>
        ///     References the same facade instance assigned during <see cref="Wire"/>.
        /// </remarks>
        public IWindow        Window  { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="WindowModule"/> class
        ///     with the primary engine logging service.
        /// </summary>
        /// <param name="logger">🖨️ <i>Shared logging instance used for window subsystem diagnostics.</i></param>
        public WindowModule(
            ILogger          logger,
            WindowSettings   windowSettings,
            WindowConfig     windowConfig,
            GraphicsSettings graphicsSettings,
            GraphicsConfig   graphicsConfig)
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(windowSettings);
            ArgumentNullException.ThrowIfNull(windowConfig);
            ArgumentNullException.ThrowIfNull(graphicsSettings);
            ArgumentNullException.ThrowIfNull(graphicsConfig);

            this.logger           = logger;
            this.windowSettings   = windowSettings;
            this.windowConfig     = windowConfig;
            this.graphicsSettings = graphicsSettings;
            this.graphicsConfig   = graphicsConfig;

            logger.Debug(
                LogCategory,
                LogContext,
                "WindowModule constructed"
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
        ///     🏗️ Intentionally skipped because the window subsystem requires no
        ///     early buffer allocations or pre-initialization.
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
        ///     🛠️ Intentionally skipped because window configuration parsing and
        ///     setup are deferred to the <see cref="Wire"/> phase.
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
        ///     🔌 Resolves <see cref="IWindowBackendServices"/> from the service context
        ///     and creates the corresponding <see cref="IWindowBackendResolver"/>.
        ///
        ///     <para>
        ///         The resolver uses the configured window and graphics settings to
        ///         resolve the concrete <see cref="IWindowBackend"/>.
        ///     </para>
        ///
        ///     <para>
        ///         After backend resolution, the module creates the
        ///         <see cref="WindowContext"/> from the backend window context and
        ///         creates the <see cref="WindowFacade"/> from the backend window.
        ///     </para>
        /// </remarks>
        /// <param name="context">🧩 <i>Shared module context used for module dependency resolution.</i></param>
        /// <param name="services">🧷 <i>Shared service container providing type-based service lookup.</i></param>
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

            var backendServices = services.Get<IWindowBackendServices>();

            resolver = backendServices.CreateResolver(
                windowConfig,
                graphicsConfig,
                graphicsSettings,
                logger
            );

            Backend = resolver.Resolve(
                windowSettings,
                windowConfig
            );

            Context = new WindowContext(Backend.WindowContext);

            Facade = new WindowFacade(Backend.Window);

            Window = Facade;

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
        ///     🔍 Verifies that the window backend has been successfully resolved
        ///     and assigned during the <see cref="Wire"/> phase.
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        ///     Thrown if <see cref="Backend"/> has not been initialized during
        ///     <see cref="Wire"/>.
        /// </exception>
        public void Validate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Validate window module"
            );
            if (Backend is null)
                throw new InvalidOperationException(
                    "Window backend dependency is not initialized."
            );

            if (Context is null)
                throw new InvalidOperationException(
                    "Window context is not initialized."
            );

            if (Facade is null)
                throw new InvalidOperationException(
                    "Window facade is not initialized."
            );

            if (Window is null)
                throw new InvalidOperationException(
                    "Window instance is not initialized."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🚀 Intentionally skipped because window initialization and backend
        ///     setup are fully completed during the <see cref="Wire"/> phase.
        /// </remarks>
        public void Activate()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Activate skipped (window already initialized in Wire phase)"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🔁 Intentionally skipped because the window subsystem does not register
        ///     systems into the engine execution loop directly.
        ///
        ///     <para>
        ///         Window events and messaging loops are managed by the underlying
        ///         window backend.
        ///     </para>
        /// </remarks>
        /// <param name="registry">📚 <i>Central runtime registry provided by the module orchestrator.</i></param>
        public void Runtime(IRuntimeRegistry registry)
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Runtime skipped"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🧹 Clears the active <see cref="Backend"/> reference together with
        ///     the internally cached <see cref="IWindowInputContext"/> and
        ///     <see cref="INativeWindowHandle"/> references.
        ///
        ///     <para>
        ///         Transitive backend disposal is handled by the backend system.
        ///     </para>
        /// </remarks>
        public void Dispose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

            Backend = null!;

            inputContext = null;
            nativeHandle = null;

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }
    }
}
