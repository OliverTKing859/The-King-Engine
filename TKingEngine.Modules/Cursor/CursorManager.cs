using TKingEngine.Abstractions.Core.Lifecycle;

using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Modules.Cursor.State;

namespace TKingEngine.Modules.Cursor
{
    /// <summary>
    ///     Module-level manager responsible for coordinating cursor state during the engine lifecycle.
    ///     Bridges <see cref="ISilkNetCursorController"/> (Infrastructure layer) with the Input system.
    /// </summary>
    /// <remarks>
    ///     This manager runs inside the <see cref="IPreTickable"/> phase to ensure cursor constraints
    ///     are applied before gameplay logic executes.
    /// </remarks>
    public sealed class CursorManager :
        IPreTickable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Cursor;
        // ═══ Logging Context
        private static readonly string      LogContext = "Manager";

        // ═══ Engine Input State
        private readonly CursorState state;


        public CursorState State => state;
        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates a new instance of <see cref="CursorManager"/>.
        /// </summary>
        /// <param name="controller">Platform cursor controller implementation.</param>
        /// <param name="logger">Engine logger instance.</param>
        public CursorManager(
            ILogger     logger,
            CursorState state
            )
        {
            this.logger     = logger;
            this.state      = state;
        }

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════

        /// <inheritdoc />
        public void TickPre(
            double delta
            )
        {
            state.ApplyConfinement();
        }
    }
}
