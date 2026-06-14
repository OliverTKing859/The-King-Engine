using TKingEngine.Abstractions.Engine.Core.Context;
using TKingEngine.Abstractions.Engine.Core.Features;
using TKingEngine.Abstractions.Engine.Core.Loop;
using TKingEngine.Abstractions.Engine.Core.Runtime;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Module.Cursor;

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
    internal sealed class CursorModule : IEngineFeatures, IWireableModule, IActivateableModule
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Root;
        // ═══ Logging Context
        private static readonly string      LogContext  = "CursorModule";

        // ════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════
        // ═══ Core engine services (logging, time, events)
        private CoreModule   core   = null!;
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
        ///     Shared engine logger instance.
        /// </summary>
        public ILogger  Logger { get; }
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
        public CursorModule(ILogger logger)
        {
            Logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Resolves required dependencies from the engine module context.
        /// </summary>
        /// <remarks>
        ///     This phase only connects dependencies and does not create runtime objects.
        /// </remarks>
        public void Wire(IEngineModuleContext context)
        {
            Logger.Debug(
                LogCategory,
                LogContext,
                "Wire phase started"
            );

            core   = context.Get<CoreModule>();
            window = context.Get<WindowModule>();
            input  = context.Get<InputModule>();

            Logger.Info(
                LogCategory,
                LogContext,
                "Wire phase completed"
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
        public void Activate(IEngineLoopBuilder loop)
        {
            Logger.Debug(
                LogCategory,
                LogContext,
                "Activate phase started"
            );

            var mouse = input.Manager
                .Devices
                .OfType<MouseDevice>()
                .FirstOrDefault();

            if (mouse?.RawMouse is null)
            {
                Logger.Info(
                    LogCategory,
                    LogContext,
                    "No mouse device found — cursor disabled"
                );

                return;
            }

            Manager = new CursorManager(
                new CursorController(window.Window, mouse.RawMouse, mouse),
                core.Logger
            );

            Logger.Info(
                LogCategory,
                LogContext,
                "Activate phase completed"
            );
        }
    }
}
