using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Input.Sink;
using TKingEngine.Abstractions.Core.Engine.Math;
using TKingEngine.Abstractions.Input.Enums.Control.Gamepad;
using TKingEngine.Abstractions.Input.Enums.Control.Mouse;
using TKingEngine.Abstractions.Input.Enums.Control.Keyboard;

namespace TKingEngine.Modules.Input.State
{
    /// <summary>
    /// Central runtime state container for all input sources (Keyboard, Mouse, Gamepad).
    /// Part of the <see cref="TKingEngine.Modules.Input"/> layer and acts as a sink for
    /// low-level input events defined in <see cref="TKingEngine.Abstractions.Input.Sink"/>.
    /// </summary>
    /// <remarks>
    /// This class is frame-driven and must be updated via <see cref="BeginFrame"/> and <see cref="EndFrame"/>.
    /// It is designed for high-performance polling in a voxel-based real-time engine.
    /// 
    /// ⚠️ NOT thread-safe. Must only be accessed from InputManager thread.
    /// </remarks>
    public sealed class InputState : IInputSink
    {
        // ════════════════════════════════════════════════════════════
        // LOGGER (ENGINE DI)
        // ════════════════════════════════════════════════════════════
        private readonly ILogger logger;

        // ════════════════════════════════════════════════════════════
        // KEYBOARD STATE TRACKING
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// The set of currently pressed keyboard keys.
        /// </summary>
        internal ulong CurrentKeys;

        /// <summary>
        /// The set of keyboard keys pressed in the previous frame.
        /// </summary>
        internal ulong PreviousKeys;

        // ════════════════════════════════════════════════════════════
        // MOUSE STATE TRACKING
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// The set of currently pressed mouse buttons.
        /// </summary>
        internal ulong CurrentMouseButtons;

        /// <summary>
        /// The set of mouse buttons pressed in the previous frame.
        /// </summary>
        internal ulong PreviousMouseButtons;

        /// <summary>
        /// The current position of the mouse cursor.
        /// </summary>
        internal Vec2D<float> MousePosition;

        /// <summary>
        /// The delta movement of the mouse cursor since the last frame.
        /// </summary>
        internal Vec2D<float> MouseDelta;

        /// <summary>
        /// The scroll delta value for the mouse wheel.
        /// </summary>
        internal float ScrollDelta;

        // ════════════════════════════════════════════════════════════
        // GAMEPAD STATE TRACKING
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// The set of currently pressed gamepad buttons.
        /// </summary>
        internal ulong CurrentGamepadButtons;

        /// <summary>
        /// The set of gamepad buttons pressed in the previous frame.
        /// </summary>
        internal ulong PreviousGamepadButtons;

        /// <summary>
        /// Fixed-size array for all GamepadAxis values.
        /// No Dictionary lookup = faster + allocation-free.
        /// </summary>
        internal readonly float[] Axes = new float[Enum.GetValues<GamepadAxis>().Length];

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of <see cref="InputState"/>.
        /// </summary>
        /// <param name="logger">Engine logger instance for lifecycle and debugging output.</param>
        public InputState(ILogger logger)
        {
            this.logger = logger;

            logger.Info("[INPUT] InputState initialized");
        }

        // ════════════════════════════════════════════════════════════
        // FRAME MAGAGEMENT (called by InputManager)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Prepares input state for a new frame by snapshotting previous input state.
        /// </summary>
        /// <remarks>
        /// Called once per frame by the InputManager in the engine update loop.
        /// Must not be called multiple times per frame.
        /// </remarks>
        internal void BeginFrame()
        {
            // ═══ Keyboard
            PreviousKeys = CurrentKeys;

            // ═══ Mouse
            PreviousMouseButtons = CurrentMouseButtons;

            // ═══ Gamepad
            PreviousGamepadButtons = CurrentGamepadButtons;

            // ═══ Reset per-frame accumulators
            MouseDelta = Vec2D<float>.Zero;
            ScrollDelta = 0f;
        }

        /// <summary>
        /// Finalizes the frame processing.
        /// <para>
        /// This method is called at the end of each frame by the <see cref="InputManager"/>.
        /// </para>
        /// </summary>
        public void EndFrame()
        {
            // Currently reserved for future pipeline hooks (input filtering, smoothing, etc.)
            // For mouse smoothing – relevant later
        }

        // ════════════════════════════════════════════════════════════
        // IINPUTSINK – KEYBOARD
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnKeyDown(KeyCode key) => CurrentKeys |= Bit(key);

        /// <inheritdoc />
        public void OnKeyUp(KeyCode key) => CurrentKeys &= ~Bit(key);

        // ════════════════════════════════════════════════════════════
        // IINPUTSINK – MOUSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseButtonDown(MouseButton button) => CurrentMouseButtons |= Bit(button);

        /// <inheritdoc />
        public void OnMouseButtonUp(MouseButton button) => CurrentMouseButtons &= ~Bit(button);

        /// <inheritdoc />
        public void OnMouseMove(Vec2D<float> position, Vec2D<float> delta)
        {
            MousePosition = position;

            MouseDelta = MouseDelta + delta;
        }

        /// <inheritdoc />
        public void OnScroll(float delta) => ScrollDelta += delta;

        // ════════════════════════════════════════════════════════════
        // IINPUTSINK – GAMEPAD
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadButtonDown(GamepadButton button) => CurrentGamepadButtons |= Bit(button);

        /// <inheritdoc />
        public void OnGamepadButtonUp(GamepadButton button) => CurrentGamepadButtons &= ~Bit(button);

        /// <inheritdoc />
        public void OnGamepadAxis(GamepadAxis axis, float value)
        {
            int index = (int)axis;

            if ((uint)index >= (uint)Axes.Length)
                return; // ═══ safety guard against invalid enum values

            Axes[index] = value;
        }

        // ════════════════════════════════════════════════════════════
        // HELPER BIT METHOD
        // ════════════════════════════════════════════════════════════
        private static ulong Bit(KeyCode key)
        {
            return 1UL << (int)key;
        }

        private static ulong Bit(MouseButton mouseButton)
        {
            return 1UL << (int)mouseButton;
        }

        private static ulong Bit(GamepadButton gamepadButton)
        {
            return 1UL << (int)gamepadButton;
        }
    }
}
