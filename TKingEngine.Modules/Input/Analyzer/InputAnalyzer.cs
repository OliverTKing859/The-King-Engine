using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.API.Module.Input.Mapping.Axis;

using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Modules.Input.Device.Type;
using TKingEngine.Modules.Input.Analyzer.Axis;
using TKingEngine.Modules.Input.Analyzer.Gamepad;
using TKingEngine.Modules.Input.Analyzer.Keyboard;
using TKingEngine.Modules.Input.Analyzer.Mouse;
using TKingEngine.Modules.Input.Composition.Chord;
using TKingEngine.Modules.Input.Composition.Token;
using TKingEngine.Modules.Input.Constant;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Modules.Input.Analyzer
{
    /// <summary>
    ///     ⚙️ <b>High-level input analysis facade</b> providing a unified
    ///     gameplay-oriented API across keyboard, mouse, and gamepad input.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="InputAnalyzer"/> is the central coordination layer
    ///         of the input analysis pipeline. It receives high-level input
    ///         queries and delegates device-specific evaluation to the
    ///         specialized analyzers.
    ///     </para>
    ///     <para>
    ///         The specialized analyzers are:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>
    ///                     ⌨️ <see cref="KeyboardAnalyzer"/> — keyboard button state
    ///                     and temporal analysis.
    ///                 </description>
    ///             </item>
    ///             <item>
    ///                 <description>
    ///                     🖱️ <see cref="MouseAnalyzer"/> — mouse button state
    ///                     and temporal analysis.
    ///                 </description>
    ///             </item>
    ///             <item>
    ///                 <description>
    ///                     🎮 <see cref="GamepadAnalyzer"/> — gamepad button state
    ///                     and temporal analysis.
    ///                 </description>
    ///             </item>
    ///             <item>
    ///                 <description>
    ///                     🎚️ <see cref="AxisAnalyzer"/> — gamepad axis and
    ///                     analog stick processing.
    ///                 </description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         The facade is responsible for:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>Coordinating specialized analyzers</description>
    ///             </item>
    ///             <item>
    ///                 <description>Updating device-specific temporal analysis</description>
    ///             </item>
    ///             <item>
    ///                 <description>Routing token queries by input device type</description>
    ///             </item>
    ///             <item>
    ///                 <description>Evaluating input chords and modifier combinations</description>
    ///             </item>
    ///             <item>
    ///                 <description>Exposing processed gamepad axis values</description>
    ///             </item>
    ///             <item>
    ///                 <description>Exposing processed analog stick vectors</description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         Input device state itself is not owned by this analyzer. The
    ///         analyzer operates on the shared <see cref="IInputState"/> supplied
    ///         during construction.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputAnalyzer"/>
    ///         <seealso cref="IInputState"/>
    ///         <seealso cref="InputToken"/>
    ///         <seealso cref="InputChord"/>
    ///         <seealso cref="KeyboardAnalyzer"/>
    ///         <seealso cref="MouseAnalyzer"/>
    ///         <seealso cref="GamepadAnalyzer"/>
    ///         <seealso cref="AxisAnalyzer"/>
    ///     </para>
    /// </remarks>
    internal sealed class InputAnalyzer : IInputAnalyzer
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Logging category assigned to input processing.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier for the input analyzer.</i></summary>
        private static readonly string      LogContext  = "Analyzer";

        /// <summary>⌨️ <i>Keyboard-specific input analyzer.</i></summary>
        private readonly KeyboardAnalyzer _keyboard;
        /// <summary>🖱️ <i>Mouse-specific input analyzer.</i></summary>
        private readonly MouseAnalyzer    _mouse;
        /// <summary>🎮 <i>Gamepad button-specific input analyzer.</i></summary>
        private readonly GamepadAnalyzer  _gamepad;
        /// <summary>🎚️ <i>Gamepad axis and analog stick analyzer.</i></summary>
        private readonly AxisAnalyzer     _axis;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputAnalyzer"/> class
        ///     and creates the specialized input analyzers.
        /// </summary>
        /// <param name="state">
        ///     📦 <i>Shared input state containing current and previous device states
        ///     and analog axis values.</i>
        /// </param>
        /// <param name="logger">🖨️ <i>Engine logger instance used by the analyzer components.</i></param>
        /// <remarks>
        ///     <para>
        ///         The created analyzers share the supplied input state and logger.
        ///         Device-specific processing remains encapsulated within their
        ///         respective analyzer classes.
        ///     </para>
        /// </remarks>
        public InputAnalyzer(IInputState state, ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(state);
            ArgumentNullException.ThrowIfNull(logger);

            _keyboard = new KeyboardAnalyzer(state, logger);

            _mouse    = new MouseAnalyzer(state, logger);

            _gamepad  = new GamepadAnalyzer(state, logger);

            _axis     = new AxisAnalyzer(state, logger);

            logger.Debug(
                LogCategory,
                LogContext,
                "InputAnalyzer initialized"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // UPDATE PIPELINE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///         The update is forwarded to the keyboard, mouse, and gamepad
        ///         analyzers so their temporal state remains synchronized with
        ///         the current frame.
        ///     </para>
        ///     <para>
        ///         Axis processing does not require a separate update step because
        ///         its values are evaluated directly from the current input state.
        ///     </para>
        /// </remarks>
        public void Update(double delta, double time)
        {
            _keyboard.Update(delta, time);
            _mouse.Update(delta, time);
            _gamepad.Update(delta, time);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CHORD TRIGGERED
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///         Modifier tokens are always required to be held.
        ///         The <see cref="InputChord.PrimaryToken"/> is evaluated according
        ///         to <see cref="InputChord.TriggerType"/>.
        ///     </para>
        ///     <para>
        ///         Supported trigger types are:
        ///         <list type="bullet">
        ///             <item><description>Pressed</description></item>
        ///             <item><description>Held</description></item>
        ///             <item><description>Released</description></item>
        ///             <item><description>LongPress</description></item>
        ///             <item><description>DoublePress</description></item>
        ///         </list>
        ///     </para>
        /// </remarks>
        public bool IsChordTriggered(InputChord chord)
        {
            if (chord.Count == 0)
                return false;

            var modifiers = chord.ModifierTokens;

            // ═══ Modifiers are always held.
            for (int i = 0; i < modifiers.Length; i++)
            {
                if (!IsDown(modifiers[i]))
                    return false;
            }

            // ═══ Primary token determines the trigger semantics.
            return chord.TriggerType switch
            {
                InputActionType.Pressed
                    => IsPressed(chord.PrimaryToken),

                InputActionType.Held
                    => IsDown(chord.PrimaryToken),

                InputActionType.Released
                    => IsReleased(chord.PrimaryToken),

                InputActionType.LongPress
                    => IsLongPressed(chord.PrimaryToken),

                InputActionType.DoublePress
                    => IsDoublePressed(chord.PrimaryToken),

                _ => false

            };
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TOKEN STATE API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     The query is routed to the analyzer associated with
        ///     <see cref="InputToken.Device"/>.
        /// </remarks>
        public bool IsDown(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard => _keyboard.IsDown(token),
                InputDeviceType.Mouse    => _mouse.IsDown(token),
                InputDeviceType.Gamepad  => _gamepad.IsDown(token),

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsPressed(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard => _keyboard.IsPressed(token),
                InputDeviceType.Mouse    => _mouse.IsPressed(token),
                InputDeviceType.Gamepad  => _gamepad.IsPressed(token),

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsReleased(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard => _keyboard.IsReleased(token),
                InputDeviceType.Mouse    => _mouse.IsReleased(token),
                InputDeviceType.Gamepad  => _gamepad.IsReleased(token),

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsLongPressed(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard => _keyboard.IsLongPressed(token),
                InputDeviceType.Mouse    => _mouse.IsLongPressed(token),
                InputDeviceType.Gamepad  => _gamepad.IsLongPressed(token),

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsDoublePressed(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard => _keyboard.IsDoublePressed(token),
                InputDeviceType.Mouse    => _mouse.IsDoublePressed(token),
                InputDeviceType.Gamepad  => _gamepad.IsDoublePressed(token),

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MULTI KEY API (CHORD BASED)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsComboHeld(InputChord chord)
        {
            if (chord.Count == 0)
                return false;

            var tokens = chord.Tokens;

            for (int i = 0; i < tokens.Length; i++)
            {
                if (!IsDown(tokens[i]))
                    return false;
            }

            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Modifier tokens are evaluated as held inputs while the primary
        ///     token must produce a press transition.
        /// </remarks>
        public bool IsComboPressed(InputChord chord)
        {
            if (chord.Count == 0)
                return false;

            var modifiers = chord.ModifierTokens;

            for (int i = 0; i < modifiers.Length; i++)
            {
                if (!IsDown(modifiers[i]))
                    return false;
            }

            return IsPressed(chord.PrimaryToken);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Modifier tokens are evaluated as held inputs while the primary
        ///     token must produce a release transition.
        /// </remarks>
        public bool IsComboReleased(InputChord chord)
        {
            if (chord.Count == 0)
                return false;

            var modifiers = chord.ModifierTokens;

            for (int i = 0; i < modifiers.Length; i++)
            {
                if (!IsDown(modifiers[i]))
                    return false;
            }

            return IsReleased(chord.PrimaryToken);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Modifier tokens are evaluated as held inputs while the primary
        ///     token must produce a double-press event.
        /// </remarks>
        public bool IsComboDoublePressed(InputChord chord)
        {
            if (chord.Count == 0)
                return false;

            var modifiers = chord.ModifierTokens;

            for (int i = 0; i < modifiers.Length; i++)
            {
                if (!IsDown(modifiers[i]))
                    return false;
            }

            return IsDoublePressed(chord.PrimaryToken);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Modifier tokens are evaluated as held inputs while the primary
        ///     token determines the long-press state.
        /// </remarks>
        public bool IsComboLongPressed(InputChord chord)
        {
            if (chord.Count == 0)
                return false;

            var modifiers = chord.ModifierTokens;

            for (int i = 0; i < modifiers.Length; i++)
            {
                if (!IsDown(modifiers[i]))
                    return false;
            }

            return IsLongPressed(chord.PrimaryToken);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // GAMEPAD AXIS API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />#
        /// <remarks>
        ///     Axis processing is delegated to the <see cref="AxisAnalyzer"/>.
        /// </remarks>
        public double GetAxis(
            GamepadAxis gamepadAxis,
            double      deadzone = InputConstants.DefaultDeadzone
            )
            => _axis.GetAxis(gamepadAxis, deadzone);

        // ════════════════════════════════════════════════════════════════════════════════
        // GAMEPAD STICK API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Processing is delegated to the <see cref="AxisAnalyzer"/>.
        /// </remarks>
        public Vec2F<double> GetLeftStick(
            double deadzone = InputConstants.DefaultDeadzone,
            double curve    = 1.8
            )
            => _axis.GetLeftStick(deadzone, curve);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Processing is delegated to the <see cref="AxisAnalyzer"/>.
        /// </remarks>
        public Vec2F<double> GetRightStick(
            double deadzone = InputConstants.DefaultDeadzone,
            double curve    = 1.8
            )
            => _axis.GetRightStick(deadzone, curve);
    }
}
