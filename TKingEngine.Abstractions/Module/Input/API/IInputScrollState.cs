using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Abstractions.Module.Input.API
{
    /// <summary>
    ///     🤝 Interface exposing read-only instantaneous mouse scroll wheel delta vectors.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Exposes real-time scroll movement delta for the current frame directly from the internal
    ///         engine input state, bypassing the semantic action map pipeline.
    ///     </para>
    ///
    ///     <para>
    ///         Vector components represent horizontal (<c>X</c>) and vertical (<c>Y</c>) scrolling offsets.
    ///         Values automatically reset to zero at the end of each frame cycle.
    ///     </para>
    /// </remarks>
    public interface IInputScrollState
    {
        // ════════════════════════════════════════════════════════════════════════════════════════
        // SCROLL DELTA
        // ════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ Scroll wheel movement delta for the current frame (X = horizontal, Y = vertical).</summary>
        Vec2F<double> ScrollDelta { get; }
    }
}
