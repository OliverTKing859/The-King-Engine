using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Cursor;

using TKingEngine.Composition.Context;
using TKingEngine.Composition.Lifecycle;
using TKingEngine.Composition.Registry.Runtime;
using TKingEngine.Composition.Services;

using TKingEngine.Infrastructure.Cursor;
using TKingEngine.Infrastructure.Input.SilkNet.Devices.Mouse;

using TKingEngine.Modules.Cursor;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     Engine module responsible for cursor control and mouse integration.
    /// </summary>
    /// <remarks>
    ///     Bridges the engine window system and the input layer to provide
    ///     a unified cursor abstraction for gameplay and UI systems.
    /// </remarks>
    internal sealed class CursorModule :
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
        private static readonly string      LogContext  = "CursorModule";

        // ════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════
        // ═══ Window system used for cursor binding
        private WindowModule window = null!;
        // ═══ Input system used to retrieve mouse device
        private InputModule  input  = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Module identifier used in logs and diagnostics.
        /// </summary>
        public string   Name => "Cursor";

        /// <summary>
        ///     Cursor abstraction used by gameplay and UI systems.
        /// </summary>
        public ICursor? Manager { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes the cursor module with a shared engine logger.
        /// </summary>
        public CursorModule(
            ILogger logger
            )
        {
            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "CursorModule constructed"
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
        ///     Resolves required dependencies from the engine module context.
        /// </summary>
        /// <remarks>
        ///     This phase only connects dependencies and does not create runtime objects.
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

            window = context.Get<WindowModule>();
            input  = context.Get<InputModule>();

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
        ///     Validates that all required Cursor subsystems have been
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

            ArgumentNullException.ThrowIfNull(window);
            ArgumentNullException.ThrowIfNull(input);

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
        ///     Creates the cursor controller and binds it to the active mouse device.
        /// </summary>
        /// <remarks>
        ///     This phase requires the input system to be fully activated.
        ///     If no mouse device is available, cursor creation is skipped safely.
        /// </remarks>
        public void Activate(
            IModuleServices services
            )
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Activate started"
            );

            var mouse = input.Manager
                .Devices
                .OfType<MouseDevice>()
                .FirstOrDefault();

            if (mouse?.RawMouse is null)
            {
                logger.Info(
                    LogCategory,
                    LogContext,
                    "No mouse device found — cursor disabled"
                );

                return;
            }

            Manager = new CursorManager(
                new CursorController(window.Window, mouse.RawMouse, mouse),
                logger
            );

            logger.Info(
                LogCategory,
                LogContext,
                "Activate completed"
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
