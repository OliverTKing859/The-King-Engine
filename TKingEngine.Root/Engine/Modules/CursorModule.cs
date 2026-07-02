using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Cursor;
using TKingEngine.Abstractions.Infrastructure.Logger;

using TKingEngine.Composition.Context;
using TKingEngine.Composition.Lifecycle;
using TKingEngine.Composition.Registry.Runtime;
using TKingEngine.Composition.Services;

using TKingEngine.Infrastructure.Cursor;

using TKingEngine.Modules.Cursor;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     ⚙️ Engine module responsible for cursor control and mouse integration.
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
        /// <inheritdoc />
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
        /// <param name="logger">Shared engine logger.</param>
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
        /// <remarks>
        ///     Cursor module does not perform any build-time initialization.
        ///     All required dependencies are resolved during the Wire phase,
        ///     where access to the module context is available.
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
        ///     Configuration phase is intentionally skipped.
        ///     Cursor behavior is fully defined by runtime input state
        ///     and window binding during activation.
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
        ///     Resolves required dependencies from the engine context:
        ///     window system and input system.
        ///     
        ///     No runtime objects are created in this phase.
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
        /// <inheritdoc />
        /// <remarks>
        ///     Ensures that required dependencies (WindowModule, InputModule)
        ///     are correctly wired before activation.
        ///     
        ///     Missing dependencies indicate a broken bootstrap sequence.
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
        /// <inheritdoc />
        /// <remarks>
        ///     Binds the cursor system to the active mouse device provided
        ///     by the input module.
        ///     
        ///     If no mouse device is available, the cursor system is safely disabled.
        ///     No runtime loop registration is performed here.
        /// </remarks>
        public void Activate()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Activate started"
            );

            /*
            var mouse = input.manager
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
            )

            */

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
        /// <remarks>
        ///     Cursor module does not register any runtime systems.
        ///     All cursor updates are driven indirectly through input and window systems.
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
        ///     Cursor module does not own unmanaged resources directly.
        ///     Disposal is handled implicitly by the underlying window and input systems.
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
