using TKingEngine.Abstractions.Core.Engine.Lifecycle;
using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Input.Cursor;

using EngineCursorMode = TKingEngine.Abstractions.Input.Enums.Cursor.CursorMode;

namespace TKingEngine.Modules.Input.Cursor
{
    /// <summary>
    /// Module-level manager responsible for coordinating cursor state during the engine lifecycle.
    /// Bridges <see cref="ICursorController"/> (Infrastructure layer) with the Input system.
    /// </summary>
    /// <remarks>
    /// This manager runs inside the <see cref="IPreTickable"/> phase to ensure cursor constraints
    /// are applied before gameplay logic executes.
    /// </remarks>
    public sealed class CursorManager : IPreTickable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Infrastructure cursor controller (Silk.NET abstraction)
        private readonly ICursorController controller;
        // ═══ Engine logger for debug and lifecycle tracing
        private readonly ILogger logger;

        /// <summary>
        /// Gets the current active cursor mode.
        /// </summary>
        public EngineCursorMode CurrentMode
            => controller.CurrentMode;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates a new instance of <see cref="CursorManager"/>.
        /// </summary>
        /// <param name="controller">Platform cursor controller implementation.</param>
        /// <param name="logger">Engine logger instance.</param>
        public CursorManager(ICursorController controller, ILogger logger)
        {
            this.controller = controller;
            this.logger = logger;

            logger.Info("[INPUT] CursorManager created");
        }

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Sets the engine cursor mode.
        /// </summary>
        /// <param name="cursorMode">Target cursor mode.</param>
        public void SetCursorMode(EngineCursorMode cursorMode)
        {
            controller.SetCursorMode(cursorMode);
            logger.Info($"[INPUT] CursorManager set mode to {cursorMode}");
        }

        /// <inheritdoc />
        public void TickPre(double delta)
        {
            controller.Update();
        }
    }
}
