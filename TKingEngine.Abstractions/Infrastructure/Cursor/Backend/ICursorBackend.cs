using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Devices;

namespace TKingEngine.Abstractions.Infrastructure.Cursor.Backend
{
    /// <summary>
    ///     ⚙️ Abstraction over a concrete cursor backend implementation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         All cursor backends (Silk.NET, GLFW, SDL) must implement
    ///         this interface and provide an engine-facing <see cref="ICursorDevice"/>.
    ///     </para>
    ///
    ///     <para>
    ///         The backend is a pure transport layer — it holds no cursor logic.
    ///         All logic lives in <c>TKingEngine.Modules.Cursor.CursorManager</c>.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c> (infrastructure seam).
    ///     </para>
    /// </remarks>
    public interface ICursorBackend
    {
        // ════════════════════════════════════════════════════════════════
        // DEVICE
        // ════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖱️ Engine-facing cursor device provided by this backend.
        /// </summary>
        ICursorDevice Device { get; }
    }
}
