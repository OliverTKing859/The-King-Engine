using TKingEngine.Abstractions.Core.Lifecycle;
using TKingEngine.Abstractions.Infrastructure.Cursor.API.SilkNet.Controller;
using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Cursor;
using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Cursor.Modes;
using TKingEngine.Abstractions.Infrastructure.Logger;
using EngineCursorMode = TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Cursor.Modes.CursorMode;

namespace TKingEngine.Modules.Cursor
{
    /// <summary>
    ///     Module-level manager responsible for coordinating cursor state during the engine lifecycle.
    ///     Bridges <see cref="ICursorController"/> (Infrastructure layer) with the Input system.
    /// </summary>
    /// <remarks>
    ///     This manager runs inside the <see cref="IPreTickable"/> phase to ensure cursor constraints
    ///     are applied before gameplay logic executes.
    /// </remarks>
    public sealed class CursorManager : ICursor ,IPreTickable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly ILogger            logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Cursor;
        // ═══ Logging Context
        private static readonly string      LogContext = "Manager";

        // ═══ Infrastructure cursor controller (Silk.NET abstraction)
        private readonly ICursorController controller;

        /// <summary>
        ///     Gets the current active cursor mode.
        /// </summary>
        public EngineCursorMode CurrentMode
            => controller.CurrentMode;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates a new instance of <see cref="CursorManager"/>.
        /// </summary>
        /// <param name="controller">Platform cursor controller implementation.</param>
        /// <param name="logger">Engine logger instance.</param>
        public CursorManager(ICursorController controller, ILogger logger)
        {
            this.controller = controller;
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════

        /// <inheritdoc />
        public void TickPre(double delta)
        {
            controller.Update();
        }

        /// <summary>
        ///     Sets the engine cursor mode.
        /// </summary>
        /// <param name="cursorMode">Target cursor mode.</param>
        public void SetCursorMode(EngineCursorMode cursorMode)
        {
            controller.SetCursorMode(cursorMode);

            logger.Debug(
                LogCategory,
                LogContext,
                $"CursorManager set mode to {cursorMode}"
            );
        }

        /// <summary>
        ///     Gets the current cursor mode.
        /// </summary>
        /// <returns>Active engine cursor mode.</returns>
        public CursorMode GetCursorMode()
        {
            if (controller is null)
                throw new InvalidOperationException(
                    "CursorManager is not attached. Call AttachCursor() before using cursor features.");

            return controller.CurrentMode;
        }
    }
}
