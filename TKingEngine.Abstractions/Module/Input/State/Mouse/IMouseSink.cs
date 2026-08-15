using TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Abstractions.Module.Input.State.Mouse
{
    /// <summary>
    ///     🖱️ <b>Mouse input sink interface</b> defining callbacks for receiving
    ///     normalized mouse input events.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as the mouse-specific abstraction boundary between input
    ///         backends and the engine input state system.
    ///     </para>
    ///
    ///     <para>
    ///         Provides callbacks for cursor movement, button state changes,
    ///         and scroll input.
    ///     </para>
    ///
    ///     <para>
    ///         Implementations are expected to be <b>allocation-free</b>,
    ///         <b>high-frequency safe</b>, and executed synchronously.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IInputSink"/>
    ///     </para>
    /// </remarks>
    public interface IMouseSink
    {
        // ════════════════════════════════════════════════════════════
        // MOUSE INPUT
        // ════════════════════════════════════════════════════════════
        /// <summary>🖱️ Handles mouse cursor movement and delta accumulation.</summary>
        /// <param name="position">🖱️ <i>The absolute cursor position in screen space.</i></param>
        /// <param name="delta">🖱️ <i>The movement delta relative to the last sample.</i></param>
        void OnMouseMove(
            Vec2F<double> position,
            Vec2F<double> delta
        );

        /// <summary>🖱️ Handles mouse button press input events.</summary>
        /// <param name="button">🖱️ <i>The mouse button that was pressed.</i></param>
        void OnMouseButtonDown(MouseButton button);

        /// <summary>🖱️ Handles mouse button release input events.</summary>
        /// <param name="button">🖱️ <i>The mouse button that was released.</i></param>
        void OnMouseButtonUp(MouseButton button);

        /// <summary>🖱️ Resets the accumulated mouse movement delta for the current frame.</summary>
        void ResetDelta();

        /// <summary>🖱️ Handles mouse wheel scrolling input events.</summary>
        /// <param name="delta">🖱️ <i>The scroll delta vector containing horizontal and vertical offsets.</i></param>
        void OnScroll(Vec2F<double> delta);
    }
}
