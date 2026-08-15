using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse;
using TKingEngine.Abstractions.Module.Input.State;

using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Modules.Input.State.Gamepad;
using TKingEngine.Modules.Input.State.Keyboard;
using TKingEngine.Modules.Input.State.Mouse;

namespace TKingEngine.Modules.Input.State
{
    /// <summary>
    ///     📦 <b>Frame-based input state container</b> storing processed device input states
    ///     received through <see cref="IInputSink"/> and providing high-performance queries
    ///     for keyboard, mouse, and gamepad states.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Stores high-frequency input events emitted during frame execution and provides deterministic state switching between frame ticks.
    ///         Keyboard keys are represented in a 128-bit bitmask layout using two 64-bit segments to prevent heap allocations.
    ///     </para>
    ///
    ///     <para>
    ///         The lifecycle execution per frame consists of:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref = "CommitFrame" /></ term >
    ///                 < description >
    ///                     🔄 Copies current button states into previous frame history
    ///                     and resets per - frame accumulated values.
    ///                 </description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref = "EndFrame" /></ term >
    ///                 < description >
    ///                     🔄 Reserved lifecycle callback for future input post-processing.
    ///                 </description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputSink"/>
    ///         <seealso cref="KeyCode"/>
    ///         <seealso cref="MouseButton"/>
    ///         <seealso cref="GamepadButton"/>
    ///         <seealso cref="GamepadAxis"/>
    ///     </para>
    /// </remarks>
    public sealed class InputState : IInputSink
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "State";

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ Keyboard input state.</summary>
        internal KeyboardState Keyboard { get; }

        /// <summary>🖱️ Mouse input state.</summary>
        internal MouseState    Mouse    { get; }

        /// <summary>🎮 Gamepad input state.</summary>
        internal GamepadState  Gamepad  { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputState"/> class using the specified logging infrastructure.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging service used for diagnostics and runtime input warnings.</i></param>
        public InputState(ILogger logger)
        {
            this.logger = logger;

            Keyboard = new KeyboardState(logger);
            Mouse    = new MouseState(logger);
            Gamepad  = new GamepadState(logger);

            logger.Debug(
                LogCategory,
                LogContext,
                "InputState initialized"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Commits all device states for the current frame.
        /// </summary>
        internal void CommitFrame()
        {
            Keyboard.CommitFrame();
            Mouse.CommitFrame();
            Gamepad.CommitFrame();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Performs post-processing for all device states.
        /// </summary>
        internal void EndFrame()
        {
            Keyboard.EndFrame();
            Mouse.EndFrame();
            Gamepad.EndFrame();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // IINPUTSINK – KEYBOARD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnKeyDown(KeyCode key)
            => Keyboard.OnKeyDown(key);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnKeyUp(KeyCode key)
            => Keyboard.OnKeyUp(key);

        // ════════════════════════════════════════════════════════════════════════════════
        // IINPUTSINK – MOUSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseButtonDown(MouseButton button)
            => Mouse.OnMouseButtonDown(button);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseButtonUp(MouseButton button)
            => Mouse.OnMouseButtonUp(button);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseMove(Vec2F<double> position, Vec2F<double> delta)
            => Mouse.OnMouseMove(position, delta);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void ResetDelta()
            => Mouse.ResetDelta();

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnScroll(Vec2F<double> delta)
            => Mouse.OnScroll(delta);

        // ════════════════════════════════════════════════════════════════════════════════
        // IINPUTSINK – GAMEPAD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadButtonDown(GamepadButton button)
            => Gamepad.OnGamepadButtonDown(button);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadButtonUp(GamepadButton button)
            => Gamepad.OnGamepadButtonUp(button);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadAxis(GamepadAxis axis, double value)
            => Gamepad.OnGamepadAxis(axis, value);
    }
}
