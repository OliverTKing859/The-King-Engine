using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Input.Mapping.Mouse;
using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Modules.Input.State.Axis;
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
    internal sealed class InputState : IInputState
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "State";
        
        /// <summary>⌨️ Keyboard input state.</summary>
        private readonly IKeyboardState keyboard;
        /// <summary>🖱️ Mouse input state.</summary>
        private readonly IMouseState mouse;
        /// <summary>🎮 Gamepad input state.</summary>
        private readonly IGamepadState gamepad;
        /// <summary>🎮 Gamepad input state.</summary>
        private readonly IAxisState axis;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public IKeyboardState Keyboard => keyboard;
        public IMouseState    Mouse    => mouse;
        public IGamepadState  Gamepad  => gamepad;
        public IAxisState     Axis     => axis;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputState"/> class using the specified logging infrastructure.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging service used for diagnostics and runtime input warnings.</i></param>
        public InputState(ILogger logger)
        {
            keyboard = new KeyboardState();
            mouse    = new MouseState();
            gamepad  = new GamepadState();
            axis     = new AxisState(logger);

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
        public void CommitFrame()
        {
            keyboard.CommitFrame();
            mouse.CommitFrame();
            gamepad.CommitFrame();
            axis.CommitFrame();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Performs post-processing for all device states.
        /// </summary>
        public void EndFrame()
        {
            keyboard.EndFrame();
            mouse.EndFrame();
            gamepad.EndFrame();
            axis.EndFrame();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // IINPUTSINK – KEYBOARD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnKeyDown(KeyCode key)
            => keyboard.OnKeyDown(key);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnKeyUp(KeyCode key)
            => keyboard.OnKeyUp(key);

        // ════════════════════════════════════════════════════════════════════════════════
        // IINPUTSINK – MOUSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseButtonDown(MouseButton button)
            => mouse.OnMouseButtonDown(button);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseButtonUp(MouseButton button)
            => mouse.OnMouseButtonUp(button);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseMove(Vec2F<double> position, Vec2F<double> delta)
            => mouse.OnMouseMove(position, delta);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnScroll(Vec2F<double> delta)
            => mouse.OnScroll(delta);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void MouseResetDelta()
            => mouse.MouseResetDelta();

        // ════════════════════════════════════════════════════════════════════════════════
        // IINPUTSINK – GAMEPAD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadButtonDown(GamepadButton button)
            => gamepad.OnGamepadButtonDown(button);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadButtonUp(GamepadButton button)
            => gamepad.OnGamepadButtonUp(button);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadAxis(GamepadAxis gamepadAxis, double value)
            => axis.OnGamepadAxis(gamepadAxis, value);
    }
}
