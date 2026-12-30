using TKingEngine.API.Module.Input.Mapping.Mouse;

using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Internal.Input.Sink.Mouse
{
    /// <summary>
    ///     🤝 <b>Mouse input sink contract</b> for receiving mouse movement,
    ///     button, and scroll input events.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🖱️ Defines the mouse-specific callbacks used to forward normalized
    ///         mouse input events into an input state or other mouse input consumer.
    ///     </para>
    ///
    ///     <para>
    ///         The contract covers absolute cursor position, relative movement,
    ///         button state changes, and scroll input.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interface:</i>
    ///         <seealso cref="IInputSink"/>
    ///     </para>
    /// </remarks>
    public interface IMouseSink
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // MOUSE INPUT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ Handles mouse cursor movement and its relative delta.</summary>
        /// <param name="position">🖱️ <i>Absolute cursor position in display coordinates.</i></param>
        /// <param name="delta">🖱️ <i>Relative cursor movement since the previous sample.</i></param>
        void OnMouseMove(
            Vec2F<double> position,
            Vec2F<double> delta
            );

        /// <summary>🖱️ Handles a mouse button press event.</summary>
        /// <param name="button">🖱️ <i>Mouse button that was pressed.</i></param>
        void OnMouseButtonDown(MouseButton button);

        /// <summary>🖱️ Handles a mouse button release event.</summary>
        /// <param name="button">🖱️ <i>Mouse button that was released.</i></param>
        void OnMouseButtonUp(MouseButton button);

        /// <summary>🖱️ Handles a mouse scroll input event.</summary>
        /// <param name="delta">🖱️ <i>Horizontal and vertical scroll offset.</i></param>
        void OnScroll(Vec2F<double> delta);
    }
}
