using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Infrastructure.Windowing.Backend;

using TKingEngine.Composition.Context;
using TKingEngine.Composition.Lifecycle;
using TKingEngine.Composition.Registry.Runtime;
using TKingEngine.Composition.Services;

using TKingEngine.Modules.Window;

using TKingEngine.Root.Engine.Config;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     ⚙️ Pure orchestration module for the window subsystem.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         WindowModule is a pure orchestration layer.
    ///         It does not construct window backends, does not reference
    ///         Silk.NET types directly, and has no knowledge of windowing APIs.
    ///     </para>
    ///
    ///     <para>
    ///         Responsibility is strictly limited to:
    ///     </para>
    ///
    ///     <list type="number">
    ///         <item>
    ///             Resolve the correct <see cref="IWindowBackend"/> via services.
    ///         </item>
    ///         <item>
    ///             Wrap backend into a <see cref="WindowManager"/>.
    ///         </item>
    ///         <item>
    ///             Expose the <see cref="Manager"/> to dependent modules.
    ///         </item>
    ///         <item>
    ///             Dispose owned resources during shutdown.
    ///         </item>
    ///     </list>
    ///
    ///     <para>
    ///         Window backend switching is fully data-driven via
    ///         <see cref="EngineConfig.Window"/> without code changes.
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
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Root;
        // ═══ Logging Context
        private static readonly string      LogContext  = "WindowModule";

        // ═══ Window Resolver
        private IWindowBackendResolver resolver = null!;
        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string         Name => "Window";

        /// <summary>Active window backend. Available after Activate().</summary>
        public IWindowBackend Backend { get; private set; } = null!;

        /// <summary>High-level abstraction over the native window lifecycle.</summary>
        public WindowManager  Manager { get; private set; } = null!;


        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes the WindowModule with required engine services.
        /// </summary>
        /// <param name="logger">Shared engine logger.</param>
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

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Build phase is intentionally skipped.
        ///     The window subsystem requires no pre-allocation or early initialization.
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
        ///     Window configuration is fully deferred to the Wire phase,
        ///     where platform-specific initialization occurs.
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
        ///     WindowModule has no inter-module dependencies to resolve.
        ///     All dependencies are service-based and resolved during Activate.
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

            var backendServices
                = services.Get<IWindowBackendServices>();

            resolver = backendServices.CreateResolver(
                windowConfig:     EngineConfig.Window,
                rendererConfig:   EngineConfig.Renderer,
                graphicsSettings: EngineConfig.Graphics,
                logger: logger
            );

            Backend = resolver.Resolve(
                EngineConfig.WindowBackend,
                EngineConfig.Window
            );

            Manager = new WindowManager(
                Backend.Window
            );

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
        ///     No wired dependencies to validate.
        ///     Backend validation is deferred to the Activate phase.
        /// </remarks>
        public void Validate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Validate started"
            );

            ArgumentNullException.ThrowIfNull(Backend, nameof(Backend));
            ArgumentNullException.ThrowIfNull(Manager, nameof(Manager));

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
        ///     Window backend is resolved through <see cref="IWindowBackendServices"/>.
        ///     <see cref="WindowManager"/> is constructed after backend resolution.
        ///
        ///     This phase performs no loop registration or frame execution.
        ///     Those responsibilities are handled in Runtime phase.
        /// </remarks>
        public void Activate()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Activate skipped (window already initialized in Wire phase)"
            );
        }

        // ════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Window module does not participate in runtime loop registration.
        ///     All event handling is managed internally by the window backend.
        /// </remarks>
        public void Runtime(
            IRuntimeRegistry registry
            )
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Runtime skipped"
            );
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Releases window-specific resources.
        ///     Backend cleanup is handled transitively by the backend implementation.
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

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
            );
        }
    }
}
