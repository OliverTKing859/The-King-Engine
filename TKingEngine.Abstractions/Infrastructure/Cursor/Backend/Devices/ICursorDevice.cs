using TKingEngine.Abstractions.Core.Mathematics;
using TKingEngine.Abstractions.Module.Cursor.Modes;

namespace TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Devices
{
    /// <summary>
    ///     ⚙️ Engine-facing abstraction for hardware cursor control.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This is the clean transport contract between CursorState (engine logic)
    ///         and a concrete platform backend (Silk.NET, GLFW, SDL).
    ///     </para>
    ///     <para>
    ///         Implementations handle ONLY hardware writes:
    ///         cursor mode changes and position teleports.
    ///         All engine logic lives in <c>CursorState</c>.
    ///     </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c> (infrastructure seam).
    ///     </para>
    /// </remarks>
    public interface ICursorDevice
    {
        // ════════════════════════════════════════════════════════════════
        // CURSOR MODE
        // ════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Applies the given engine cursor mode to the platform cursor.
        /// </summary>
        void SetMode(
            CursorMode cursorMode
        );

        // ════════════════════════════════════════════════════════════════
        // POSITION CONFINEMENT
        // ════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Teleports the cursor to the given position and suppresses
        ///     the resulting delta spike.
        /// </summary>
        void ConstrainPosition(
            Vec2D<float> position
        );
    }
}
