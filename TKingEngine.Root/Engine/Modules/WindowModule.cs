using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.Settings;

using TKingEngine.Composition.Lifecycle;
using TKingEngine.Composition.Context;
using TKingEngine.Composition.Services;
using TKingEngine.Composition.Registry.Runtime;

using TKingEngine.Infrastructure.Windowing.SilkNet;

using TKingEngine.Modules.Window;

using TKingEngine.Root.Engine.Config;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     ⚙️ Engine module responsible for creating and managing the native window
    ///     and its platform-specific backend (Silk.NET).
    /// </summary>
    /// <remarks>
    ///     This module is part of the ROOT bootstrap layer and is initialized
    ///     before the engine enters the main runtime loop.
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

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string        Name => "Window";

        /// <summary>
        ///     Low-level platform window implementation (Silk.NET backend).
        /// </summary>
        public SilkNetWindow Window { get; private set; } = null!;

        /// <summary>
        ///     High-level abstraction over the native window lifecycle.
        /// </summary>
        public WindowManager Manager { get; private set; } = null!;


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
        ///     Creates the native Silk.NET window and initializes the high-level
        ///     WindowManager abstraction.
        ///     
        ///     This is the first phase where platform-specific resources are allocated.
        ///     All required engine configuration is consumed from EngineConfig.Graphics
        ///     and WindowSettings.
        ///     
        ///     ⚠️ Must only be executed after all dependent modules are registered
        ///     in the module context.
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

            Window = new SilkNetWindow(
                new WindowSettings(),
                EngineConfig.Graphics,
                logger
            );

            Manager = new WindowManager(Window);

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
        ///     Ensures that both native window and window manager have been
        ///     successfully initialized.
        ///     
        ///     Any null state indicates a broken bootstrap sequence in Wire phase.
        /// </remarks>
        public void Validate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Validate started"
            );

            ArgumentNullException.ThrowIfNull(Window,       nameof(Window));
            ArgumentNullException.ThrowIfNull(Manager,      nameof(Manager));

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
        ///     Window module does not require activation phase processing.
        ///     All resources are already fully initialized during Wire phase.
        /// </remarks>
        public void Activate(
            IModuleServices services
            )
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Activate skipped (no deferred activation)"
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
        ///     Disposal is currently a no-op at module level.
        ///     Native cleanup is handled internally by SilkNetWindow and WindowManager.
        ///     
        ///     ⚠️ Future backend extensions may introduce explicit disposal requirements.
        /// </remarks>
        public void Dispose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Dispose skipped"
            );
        }
    }
}
