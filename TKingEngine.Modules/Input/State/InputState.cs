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
    ///     📦 <b>Frame-based input state container</b> coordinating the processed
    ///     keyboard, mouse, gamepad, and analog axis states.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ <b>InputState</b> acts as the central state container for the
    ///         engine input system. Incoming input events are forwarded to the
    ///         corresponding device-specific state while frame management is
    ///         propagated across all contained states.
    ///     </para>
    ///
    ///     <para>
    ///         The contained input states are:
    ///         <list type="bullet">
    ///             <item>
    ///                 <term><see cref="IKeyboardState"/></term>
    ///                 <description>⌨️ <i>Tracks the current and previous keyboard key states.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="IMouseState"/></term>
    ///                 <description>🖱️ <i>Tracks cursor position, movement and scroll deltas, and mouse button states.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="IGamepadState"/></term>
    ///                 <description>🎮 <i>Tracks the current and previous gamepad button states.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="IAxisState"/></term>
    ///                 <description>🕹️ <i>Tracks the current values of supported gamepad analog axes.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🩷 Frame management is propagated through <see cref="CommitFrame"/>
    ///         and <see cref="EndFrame"/> so that all contained device states
    ///         participate in the same input frame lifecycle.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IInputState"/>
    ///         <seealso cref="IInputSink"/>
    ///     </para>
    /// </remarks>
    internal sealed class InputState : IInputState
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Logging category assigned to the input state container.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifying the input state container.</i></summary>
        private static readonly string      LogContext  = "State";

        /// <summary>⌨️ <i>Keyboard input state.</i></summary>
        private readonly IKeyboardState _keyboard;
        /// <summary>🖱️ <i>Mouse input state.</i></summary>
        private readonly IMouseState    _mouse;
        /// <summary>🎮 <i>Gamepad button input state.</i></summary>
        private readonly IGamepadState  _gamepad;
        /// <summary>🕹️ <i>Gamepad analog axis input state.</i></summary>
        private readonly IAxisState     _axis;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IKeyboardState Keyboard => _keyboard;
        /// <inheritdoc />
        public IMouseState    Mouse    => _mouse;
        /// <inheritdoc />
        public IGamepadState  Gamepad  => _gamepad;
        /// <inheritdoc />
        public IAxisState     Axis     => _axis;
        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputState"/> class
        ///     and creates all supported device-specific input states.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging service used by the input state system.</i></param>
        public InputState(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            _keyboard = new KeyboardState(logger);
            _mouse    = new MouseState(logger);
            _gamepad  = new GamepadState(logger);
            _axis     = new AxisState(logger);
            

            logger.Debug(
                LogCategory,
                LogContext,
                "InputState initialized"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void CommitFrame()
        {
            _keyboard.CommitFrame();
            _mouse.CommitFrame();
            _gamepad.CommitFrame();
            _axis.CommitFrame();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void EndFrame()
        {
            _keyboard.EndFrame();
            _mouse.EndFrame();
            _gamepad.EndFrame();
            _axis.EndFrame();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // IINPUTSINK – KEYBOARD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnKeyDown(KeyCode key)
            => _keyboard.OnKeyDown(key);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnKeyUp(KeyCode key)
            => _keyboard.OnKeyUp(key);

        // ════════════════════════════════════════════════════════════════════════════════
        // IINPUTSINK – MOUSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseButtonDown(MouseButton button)
            => _mouse.OnMouseButtonDown(button);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseButtonUp(MouseButton button)
            => _mouse.OnMouseButtonUp(button);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnMouseMove(Vec2F<double> position, Vec2F<double> delta)
            => _mouse.OnMouseMove(position, delta);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnScroll(Vec2F<double> delta)
            => _mouse.OnScroll(delta);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void MouseResetDelta()
            => _mouse.MouseResetDelta();

        // ════════════════════════════════════════════════════════════════════════════════
        // IINPUTSINK – GAMEPAD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadButtonDown(GamepadButton button)
            => _gamepad.OnGamepadButtonDown(button);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadButtonUp(GamepadButton button)
            => _gamepad.OnGamepadButtonUp(button);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void OnGamepadAxis(GamepadAxis gamepadAxis, double value)
            => _axis.OnGamepadAxis(gamepadAxis, value);
    }
}
