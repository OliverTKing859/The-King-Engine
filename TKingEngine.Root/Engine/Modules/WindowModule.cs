using TKingEngine.Abstractions.Infrastructure.Window.Settings;
using TKingEngine.Abstractions.Infrastructure.Logger;

using TKingEngine.Infrastructure.Windowing.SilkNet;

using TKingEngine.Root.Engine.Config;
using TKingEngine.Composition.Lifecycle;
using TKingEngine.Composition.Context;
using TKingEngine.Composition.Registry;
using TKingEngine.Modules.Window;


namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     Engine module responsible for creating and managing the native window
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
        private static readonly string      LogContext  = "WindowModule";

        /// <summary>
        ///     Engine module responsible for creating and managing the native window
        ///     and its platform-specific backend (Silk.NET).
        /// </summary>
        /// <remarks>
        ///     This module is part of the ROOT bootstrap layer and is initialized
        ///     before the engine enters the main runtime loop.
        /// </remarks>
        // ════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════
        // ═══ Reference to the CoreModule for shared engine services.
        private CoreModule core = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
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
        ///     Wires the window subsystem by resolving dependencies,
        ///     creating the native Silk.NET window and initializing the window manager.
        /// </summary>
        /// <remarks>
        ///     This method is part of the engine module lifecycle (Wire phase).
        ///     It must be executed after all dependent modules (especially CoreModule)
        ///     have been registered in the module context.
        /// </remarks>
        public void Wire(IModuleContext context)
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
            );

            core = context.Get<CoreModule>();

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
        /// <summary>
        ///     Validates that the window system and dependencies are correctly initialized.
        /// </summary>
        public void Validate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Validate started"
            );

            ArgumentNullException.ThrowIfNull(Window,       nameof(Window));
            ArgumentNullException.ThrowIfNull(Manager,      nameof(Manager));
            ArgumentNullException.ThrowIfNull(core,         nameof(core));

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
        public void Activate()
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
