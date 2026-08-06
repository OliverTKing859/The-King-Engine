using System.Runtime.InteropServices;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Abstractions.Module.Input.State
{
    /// <summary>
    ///     🤝 <b>Input event sink interface</b> defining callbacks for receiving
    ///     normalized keyboard, mouse, and gamepad input events.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as the abstraction boundary between platform input backends
    ///         and the engine input state system.
    ///     </para>
    ///
    ///     <para>
    ///         Implementations are expected to be <b>allocation-free</b>, <b>high-frequency safe</b>, and executed synchronously.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="KeyCode"/>
    ///         <seealso cref="MouseButton"/>
    ///         <seealso cref="GamepadButton"/>
    ///         <seealso cref="GamepadAxis"/>
    ///     </para>
    /// </remarks>
    public interface IInputSink
    {
        // ════════════════════════════════════════════════════════════
        // KEYBOARD INPUT
        // ════════════════════════════════════════════════════════════
        /// <summary>⌨️ Handles keyboard key press input events.</summary>
        /// <param name="key">⌨️ <i>The key that was pressed.</i></param>
        void OnKeyDown(KeyCode key);

        /// <summary>⌨️ Handles keyboard key release input events.</summary>
        /// <param name="key">⌨️ <i>The key that was released.</i></param>
        void OnKeyUp(KeyCode key);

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

        /// <summary>🖱️ Handles mouse wheel scrolling input events.</summary>
        /// <param name="delta">🖱️ <i>The scroll delta vector containing horizontal and vertical offsets.</i></param>
        void OnScroll(Vec2F<double> delta);

        // ════════════════════════════════════════════════════════════
        // GAMEPAD INPUT
        // ════════════════════════════════════════════════════════════
        /// <summary>🕹️ Handles analog gamepad axis value changes.</summary>
        /// <param name="axis">🕹️ <i>The gamepad axis that registered movement.</i></param>
        /// <param name="value">🚀 <i>The normalized axis value ranging from -1.0 to 1.0.</i></param>
        void OnGamepadAxis(
            GamepadAxis axis,
            float       value
        );

        /// <summary>🎮 Handles gamepad button press input events.</summary>
        /// <param name="button">🎮 <i>The gamepad button that was pressed.</i></param>
        void OnGamepadButtonDown(GamepadButton button);

        /// <summary>🎮 Handles gamepad button release input events.</summary>
        /// <param name="button">🎮 <i>The gamepad button that was released.</i></param>
        void OnGamepadButtonUp(GamepadButton button);
    }
}
