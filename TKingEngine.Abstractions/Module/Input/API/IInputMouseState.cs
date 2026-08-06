using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Abstractions.Module.Input.API
{
    /// <summary>
    ///     🤝 Interface exposing read-only real-time mouse position and directional delta vectors.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Exposes snapshot cursor coordinates and per-frame directional delta directly from the internal
    ///         engine input state, bypassing the semantic action map pipeline for low-latency queries.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ <i>Notice:</i> Represents continuous hardware movement state rather than a semantic action.
    ///         Should be queried directly by camera systems, cursors, or free-look controllers.
    ///     </para>
    /// </remarks>
    public interface IInputMouseState
    {
        // ════════════════════════════════════════════════════════════════════════════════════════
        // MOUSE POSITION
        // ════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ Current cursor position in screen space for the active frame.</summary>
        Vec2F<double> Position { get; }

        // ════════════════════════════════════════════════════════════════════════════════════════
        // MOUSE DELTA
        // ════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ Accumulated cursor movement delta for the current frame.</summary>
        Vec2F<double> MouseDelta { get; }
    }
}
