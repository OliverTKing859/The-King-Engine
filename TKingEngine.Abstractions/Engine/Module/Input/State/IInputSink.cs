using TKingEngine.Abstractions.Engine.Core.Math;
using TKingEngine.Abstractions.Engine.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Engine.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Engine.Module.Input.Converter.Enum.Mouse;

namespace TKingEngine.Abstractions.Engine.Module.Input.State
{
    /// <summary>
    /// Defines a sink for receiving low-level input events from input devices.
    /// </summary>
    /// <remarks>
    /// Implementations of <see cref="IInputSink"/> act as receivers for raw input events
    /// emitted by <see cref="Devices.IInputDevice"/> implementations.
    ///
    /// This interface is part of the Abstraction Layer (<see cref="Abstractions"/>)
    /// and is designed to decouple platform-specific input handling from engine logic.
    /// Input sinks are expected to be allocation-free and optimized
    /// for high-frequency event dispatching.
    /// </remarks>
    public interface IInputSink
    {
        // ════════════════════════════════════════════════════════════
        // KEYBOARD
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Called when a keyboard key is pressed.
        /// </summary>
        /// <param name="key">The key that was pressed.</param>
        void OnKeyDown(KeyCode key);

        /// <summary>
        /// Called when a keyboard key is released.
        /// </summary>
        /// <param name="key">The key that was released.</param>
        void OnKeyUp(KeyCode key);

        // ════════════════════════════════════════════════════════════
        // MOUSE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Called when the mouse moves.
        /// </summary>
        /// <param name="position">The current cursor position.</param>
        /// <param name="delta">The movement delta since the last frame.</param>
        void OnMouseMove(Vec2D<float> position, Vec2D<float> delta);

        /// <summary>
        /// Called when a mouse button is pressed.
        /// </summary>
        /// <param name="button">The pressed mouse button.</param>
        void OnMouseButtonDown(MouseButton button);

        /// <summary>
        /// Called when a mouse button is released.
        /// </summary>
        /// <param name="button">The released mouse button.</param>
        void OnMouseButtonUp(MouseButton button);

        /// <summary>
        /// Called when the mouse wheel is scrolled.
        /// </summary>
        /// <param name="delta">The scroll delta value.</param>
        void OnScroll(float delta);

        // ════════════════════════════════════════════════════════════
        // GAMEPAD
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Called when a gamepad axis value changes.
        /// </summary>
        /// <param name="axis">The gamepad axis (e.g., left stick, right stick).</param>
        /// <param name="value">The current value of the axis (ranging from -1 to 1).</param>
        void OnGamepadAxis(GamepadAxis axis, float value);

        /// <summary>
        /// Called when a gamepad button is pressed.
        /// </summary>
        /// <param name="button">The pressed button.</param>
        void OnGamepadButtonDown(GamepadButton button);

        /// <summary>
        /// Called when a gamepad button is released.
        /// </summary>
        /// <param name="button">The released button.</param>
        void OnGamepadButtonUp(GamepadButton button);
    }
}
