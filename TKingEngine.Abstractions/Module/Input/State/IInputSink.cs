using TKingEngine.Abstractions.Core.Mathematics;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse;

namespace TKingEngine.Abstractions.Module.Input.State
{
    /// <summary>
    ///     ⚙️ Low-level input event sink for receiving device-generated input signals.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IInputSink"/> acts as the final reception layer for raw input events
    ///         emitted by <see cref="Infrastructure.Input.Backend.Devices.IInputDevice"/>.
    ///     </para>
    ///
    ///     <para>
    ///         This interface decouples platform-specific input systems from engine logic
    ///         and feeds the internal input pipeline.
    ///     </para>
    ///
    ///     <para>
    ///         Sinks are expected to be:
    ///         allocation-free, high-frequency safe, and frame-synchronous.
    ///     </para>
    ///
    ///     <para>
    ///         Part of the Abstraction Layer (<see cref="Abstractions"/>).
    ///     </para>
    /// </remarks>
    public interface IInputSink
    {
        // ════════════════════════════════════════════════════════════
        // KEYBOARD INPUT
        // ════════════════════════════════════════════════════════════
        /// <summary>⌨️ Called when a keyboard key is pressed.</summary>
        /// <param name="key">Pressed key.</param>
        void OnKeyDown(
            KeyCode key
        );

        /// <summary>⌨️ Called when a keyboard key is released.</summary>
        /// <param name="key">Released key.</param>
        void OnKeyUp(
            KeyCode key
        );

        // ════════════════════════════════════════════════════════════
        // MOUSE INPUT
        // ════════════════════════════════════════════════════════════
        /// <summary>🖱️ Called when the mouse moves.</summary>
        /// <param name="position">Current cursor position.</param>
        /// <param name="delta">Movement delta since last frame.</param>
        void OnMouseMove(
            Vec2D<float> position,
            Vec2D<float> delta
        );

        /// <summary>🖱️ Called when a mouse button is pressed.</summary>
        /// <param name="button">Pressed mouse button.</param>
        void OnMouseButtonDown(
            MouseButton button
        );

        /// <summary>🖱️ Called when a mouse button is released.</summary>
        /// <param name="button">Released mouse button.</param>
        void OnMouseButtonUp(
            MouseButton button
        );

        /// <summary>🖱️ Called when the mouse wheel is scrolled.</summary>
        /// <param name="delta">
        ///     Scroll delta for this event (X = horizontal, Y = vertical).
        ///     Written directly into <c>InputState</c> — not routed through the action pipeline.
        /// </param>
        void OnScroll(
            Vec2D<float> delta
        );

        // ════════════════════════════════════════════════════════════
        // GAMEPAD INPUT
        // ════════════════════════════════════════════════════════════
        /// <summary>🎮 Called when a gamepad axis value changes.</summary>
        /// <param name="axis">Gamepad axis (e.g. sticks, triggers).</param>
        /// <param name="value">Axis value in range -1 to 1.</param>
        void OnGamepadAxis(
            GamepadAxis axis,
            float value
        );

        /// <summary>🎮 Called when a gamepad button is pressed.</summary>
        /// <param name="button">Pressed button.</param>
        void OnGamepadButtonDown(
            GamepadButton button
        );

        /// <summary>🎮 Called when a gamepad button is released.</summary>
        /// <param name="button">Released button.</param>
        void OnGamepadButtonUp(
            GamepadButton button
        );
    }
}
