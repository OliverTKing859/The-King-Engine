using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Core.Engine.Math;
using TKingEngine.Abstractions.Input.Core;
using TKingEngine.Abstractions.Input.Enums.Gamepad;
using TKingEngine.Abstractions.Input.Enums.Keyboard;
using TKingEngine.Abstractions.Input.Enums.Mouse;

namespace TKingEngine.Modules.Input
{
    /// <summary>
    /// Central runtime state container for all input sources (Keyboard, Mouse, Gamepad).
    /// Part of the <see cref="TKingEngine.Modules.Input"/> layer and acts as a sink for
    /// low-level input events defined in <see cref="TKingEngine.Abstractions.Input.Core"/>.
    /// </summary>
    /// <remarks>
    /// This class is frame-driven and must be updated via <see cref="BeginFrame"/> and <see cref="EndFrame"/>.
    /// It is designed for high-performance polling in a voxel-based real-time engine.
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
        internal readonly HashSet<KeyCode> CurrentKeys = [];

        /// <summary>
        /// The set of keyboard keys pressed in the previous frame.
        /// </summary>
        internal readonly HashSet<KeyCode> PreviousKeys = [];

        // ════════════════════════════════════════════════════════════
        // MOUSE STATE TRACKING
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// The set of currently pressed mouse buttons.
        /// </summary>
        internal readonly HashSet<MouseButton> CurrentMouseButtons = [];

        /// <summary>
        /// The set of mouse buttons pressed in the previous frame.
        /// </summary>
        internal readonly HashSet<MouseButton> PreviousMouseButtons = [];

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
        internal readonly HashSet<GamepadButton> CurrentGamepadButtons = [];

        /// <summary>
        /// The set of gamepad buttons pressed in the previous frame.
        /// </summary>
        internal readonly HashSet<GamepadButton> PreviousGamepadButtons = [];

        /// <summary>
        /// The current state of gamepad axes (e.g., left stick, right stick).
        /// </summary>
        internal readonly Dictionary<GamepadAxis, float> Axes = [];

        /// <summary>
        /// The current state of gamepad triggers (e.g., left trigger, right trigger).
        /// </summary>
        internal readonly Dictionary<GamepadButton, float> TriggerValues = [];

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
            // ═══ Keyboard snapshot
            PreviousKeys.Clear();
            PreviousKeys.UnionWith(CurrentKeys);

            // ═══ Mouse snapshot
            PreviousMouseButtons.Clear();
            PreviousMouseButtons.UnionWith(CurrentMouseButtons);

            // ═══ Gamepad snapshot
            PreviousGamepadButtons.Clear();
            PreviousGamepadButtons.UnionWith(CurrentGamepadButtons);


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
        }

        // ════════════════════════════════════════════════════════════
        // IINPUTSINK – KEYBOARD
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnKeyDown(KeyCode key) => CurrentKeys.Add(key);

        /// <inheritdoc />
        public void OnKeyUp(KeyCode key) => CurrentKeys.Remove(key);

        // ════════════════════════════════════════════════════════════
        // IINPUTSINK – MOUSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseButtonDown(MouseButton button) => CurrentMouseButtons.Add(button);

        /// <inheritdoc />
        public void OnMouseButtonUp(MouseButton button) => CurrentMouseButtons.Remove(button);

        /// <inheritdoc />
        public void OnMouseMove(Vec2D<float> position, Vec2D<float> delta)
        {
            MousePosition = position;

            MouseDelta = new Vec2D<float>(
                MouseDelta.X + delta.X,
                MouseDelta.Y + delta.Y
            );
        }

        /// <inheritdoc />
        public void OnScroll(float delta) => ScrollDelta += delta;

        // ════════════════════════════════════════════════════════════
        // IINPUTSINK – GAMEPAD
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadButtonDown(GamepadButton button) => CurrentGamepadButtons.Add(button);

        /// <inheritdoc />
        public void OnGamepadButtonUp(GamepadButton button) => CurrentGamepadButtons.Remove(button);

        /// <inheritdoc />
        public void OnGamepadAxis(GamepadAxis axis, float value) => Axes[axis] = value;
    }
}
