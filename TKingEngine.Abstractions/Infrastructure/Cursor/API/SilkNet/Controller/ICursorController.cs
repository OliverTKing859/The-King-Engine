using EngineCursorMode = TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Cursor.Modes.CursorMode;

namespace TKingEngine.Abstractions.Infrastructure.Cursor.API.SilkNet.Controller
{
    /// <summary>
    /// Defines the low-level contract for controlling the platform-specific cursor.
    /// </summary>
    /// <remarks>
    /// This interface is used by the Infrastructure layer to bridge Silk.NET's cursor 
    /// management with the engine's internal state.
    /// </remarks>
    public interface ICursorController
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the current active cursor mode.
        /// </summary>
        EngineCursorMode CurrentMode { get; }

        /// <summary>
        /// Applies a specific cursor mode to the underlying windowing system.
        /// </summary>
        /// <param name="mode">The mode to apply.</param>
        void SetCursorMode(EngineCursorMode mode);

        /// <summary>
        /// Updates cursor constraints like confinement logic.
        /// </summary>
        void Update();
    }
}
