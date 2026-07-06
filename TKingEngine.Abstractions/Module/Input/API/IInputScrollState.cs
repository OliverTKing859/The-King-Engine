using TKingEngine.Abstractions.Core.Mathematics;

namespace TKingEngine.Abstractions.Module.Input.API
{
    /// <summary>
    ///     🖱️ Read-only instantaneous scroll wheel state.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Exposes the scroll delta for the current frame directly from
    ///         engine input state — bypassing the action pipeline.
    ///     </para>
    ///
    ///     <para>
    ///         X = horizontal scroll, Y = vertical scroll.
    ///         Resets to <see cref="Vec2D{T}.Zero"/> each frame via <c>CommitFrame</c>.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ This is instantaneous frame state, not a semantic action.
    ///         Do NOT bind this through <c>InputActionMap</c>.
    ///     </para>
    /// </remarks>
    public interface IInputScrollState
    {
        // ════════════════════════════════════════════════════════════════════
        // SCROLL DELTA
        // ════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ Scroll wheel delta for the current frame (X = horizontal, Y = vertical).</summary>
        Vec2D<float> ScrollDelta { get; }
    }
}
