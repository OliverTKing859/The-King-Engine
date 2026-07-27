using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend;
using TKingEngine.Abstractions.Module.Window.API;
using TKingEngine.Abstractions.Module.Window.Handle;
using TKingEngine.Abstractions.Module.Window.InputContext;

using TKingEngine.Composition.Context;
using TKingEngine.Composition.Lifecycle;
using TKingEngine.Composition.Registry.Runtime;
using TKingEngine.Composition.Services;

using TKingEngine.Modules.Window;
using TKingEngine.Modules.Window.Facade;
using TKingEngine.Root.Engine.Config;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     🧱 Pure orchestration module responsible for managing the <b>window subsystem lifecycle</b>
    ///     and decoupling backend creation from high-level window management.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <b>WindowModule</b> resolves the configured window backend,
    ///         creates the window facade and manager layer,
    ///         and exposes controlled access to window-related services.
    ///     </para>
    ///
    ///     <para>
    ///         The primary responsibilities of this module include:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="IWindowBackendResolver"/></term>
    ///                 <description>🛠️ <i>Resolves the configured <see cref="IWindowBackend"/> via composition services.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="WindowManager"/></term>
    ///                 <description>🧠 <i>Wraps the active backend instance inside a managed lifecycle controller.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Manager"/></term>
    ///                 <description>🧭 <i>Exposes window management controls to dependent engine modules.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///                 <description>🧹 <i>Tears down and nullifies owned references during engine shutdown.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         Backend selection is configuration-driven and independent
    ///         from concrete windowing implementations.
    ///     </para>
    ///     
    ///     <para>
    ///         Input context and native handles are created lazily after
    ///         successful window initialization.
    ///     </para>
    ///
    ///     <para>
    ///         ⛔ Main-Thread <b>ONLY</b>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IWindowBackend"/>
    ///         <seealso cref="IWindowBackendResolver"/>
    ///         <seealso cref="WindowManager"/>
    ///         <seealso cref="WindowFacade"/>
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
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Root;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "WindowModule";

        // ════════════════════════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🛠️ <i>Resolver strategy used to instantiate the window backend.</i></summary>
        private IWindowBackendResolver resolver = null!;
        /// <summary>🎮 <i>Lazy-cached native input context backing field.</i></summary>
        private IWindowInputContext?   inputContext;
        /// <summary>🖼️ <i>Lazy-cached native window handle backing field.</i></summary>
        private INativeWindowHandle?   nativeHandle;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string         Name => "Window";

        /// <summary>🧠 High-level manager abstraction governing the native window lifecycle.</summary>
        public WindowManager  Manager { get; private set; } = null!;
        /// <summary>🪟 Unified API facade bridging the native window instance and engine modules.</summary>
        public WindowFacade   Facade   { get; private set; } = null!;

        /// <summary>🛠️ Active window backend instance. Available after the <see cref="Wire"/> phase.</summary>
        public IWindowBackend Backend { get; private set; } = null!;
        /// <summary>🪟 Low-level window interface provided by the active backend.</summary>
        public IWindow        Window { get; private set; } = null!;

        /// <summary>
        ///     🎮 Lazily initializes and caches the underlying native input context for this window.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Must <b>ONLY</b> be accessed during <b>Activate() or later phases</b> — never during Wire().
        ///         The native view is not initialized until the window loading event triggers prior to <see cref="Activate"/>.
        ///     </para>
        ///     <para>
        ///         Ensures exactly one input context creation occurs across all dependent modules.
        ///     </para>
        ///     <para>
        ///         ⛔ Main-Thread <b>ONLY</b>.
        ///     </para>
        /// </remarks>
        public IWindowInputContext InputContext
        {
            get => inputContext ??= Facade.CreateInput();
        }

        /// <summary>
        ///     🖼️ Lazily retrieves and caches the platform-specific native window handle.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Must <b>ONLY</b> be accessed during <b>Activate() or later phases</b> — never during Wire().
        ///         The native window handle is invalid until the underlying window view has completed initialization.
        ///     </para>
        ///     <para>
        ///         Shared across graphics and rendering modules requiring platform window binding.
        ///     </para>
        ///     <para>
        ///         ⛔ Main-Thread <b>ONLY</b>.
        ///     </para>
        /// </remarks>
        public INativeWindowHandle NativeHandle
        {
            get => nativeHandle ??= Facade.GetNativeHandle();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="WindowModule"/> class
        ///     with the primary engine logging service.
        /// </summary>
        /// <param name="logger">🖨️ <i>Shared logging instance used for window subsystem diagnostics.</i></param>
        public WindowModule(
            ILogger logger
            )
        {
            this.logger = logger;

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
        ///     Intentionally skipped. The window subsystem requires no early buffer allocations or pre-initialization.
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
        ///     Intentionally skipped. Window configuration parsing and setup are deferred to the <see cref="Wire"/> phase.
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
        ///     Resolves <see cref="IWindowBackendServices"/> to create the backend resolver, resolves the concrete
        ///     <see cref="IWindowBackend"/> based on engine configuration, and constructs both <see cref="WindowFacade"/> and <see cref="WindowManager"/>.
        /// </remarks>
        /// <param name="context">🧩 <i>Shared module context used for dependency resolution.</i></param>
        /// <param name="services">🧷 <i>Shared service container providing type-based service lookup.</i></param>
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

            var backendServices
                = services.Get<IWindowBackendServices>();

            resolver = backendServices.CreateResolver(
                windowConfig:     EngineConfig.Window,
                rendererConfig:   EngineConfig.Renderer,
                graphicsSettings: EngineConfig.Graphics,
                logger:           logger
            );

            Backend = resolver.Resolve(
                EngineConfig.WindowBackend,
                EngineConfig.Window
            );

            Facade = new WindowFacade(Backend.Window);

            Manager = new WindowManager(
                logger,
                Facade
            );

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
        ///     Ensures that both the resolved <see cref="Backend"/> and created <see cref="Manager"/> instances are valid and non-null.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Thrown if <see cref="Backend"/> or <see cref="Manager"/> failed to initialize during wiring.</exception>
        public void Validate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Validate started"
            );

            ArgumentNullException.ThrowIfNull(
                Backend,
                nameof(Backend)
            );

            ArgumentNullException.ThrowIfNull(
                Manager,
                nameof(Manager)
            );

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
        ///     Intentionally skipped. Window initialization and backend setup are fully completed during the <see cref="Wire"/> phase.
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
        ///     Intentionally skipped. The window subsystem does not register systems into the execution loop directly;
        ///     window events and messaging loops are managed by the underlying backend.
        /// </remarks>
        /// <param name="registry">📚 <i>Central runtime registry provided by the orchestrator.</i></param>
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
        ///     Clears internal references to the manager, backend, input context, and native window handles.
        ///     Transitive backend disposal is handled by the backend system.
        /// </remarks>
        public void Dispose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
            );

            Manager = null!;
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
