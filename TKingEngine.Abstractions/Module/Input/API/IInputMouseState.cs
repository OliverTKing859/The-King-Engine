using TKingEngine.Abstractions.Core.Mathematics;

namespace TKingEngine.Abstractions.Module.Input.API
{
    /// <summary>
    ///     🖱️ Read-only real-time mouse position and movement state.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Exposes frame-snapshot cursor position and per-frame delta
    ///         directly from the engine input state — bypassing the action pipeline.
    ///     </para>
    ///
    ///     <para>
    ///         Consumers: Camera systems, cursor modules, free-look controllers.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ This is continuous state, not a semantic action.
    ///         Do NOT bind this through <c>InputActionMap</c>.
    ///     </para>
    /// </remarks>
    public interface IInputMouseState
    {
        // ════════════════════════════════════════════════════════════════════
        // MOUSE POSITION
        // ════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ Current cursor position in screen space (this frame).</summary>
        Vec2D<float> Position { get; }

        // ════════════════════════════════════════════════════════════════════
        // MOUSE DELTA
        // ════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ Accumulated cursor movement delta since last frame.</summary>
        Vec2D<float> MouseDelta { get; }
    }
}
