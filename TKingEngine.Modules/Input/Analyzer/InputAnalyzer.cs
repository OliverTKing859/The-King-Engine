using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices.Type;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.Action.Type;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;

using TKingEngine.Composition.Input.Chord;
using TKingEngine.Composition.Input.Constant;
using TKingEngine.Composition.Input.Token;

using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Modules.Input.Analyzer.Gamepad;
using TKingEngine.Modules.Input.Analyzer.Keyboard;
using TKingEngine.Modules.Input.Analyzer.Mouse;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Modules.Input.Analyzer
{
    /// <summary>
    ///     ⚙️ <b>High-level input analysis facade</b> providing a unified
    ///     gameplay-oriented API across keyboard, mouse, and gamepad input.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="InputAnalyzer"/> coordinates the specialized
    ///         device analyzers and exposes their functionality through a
    ///         unified input API.
    ///     </para>
    ///     <para>
    ///         Device-specific state evaluation and temporal analysis are
    ///         delegated to:
    ///         <see cref="KeyboardAnalyzer"/>,
    ///         <see cref="MouseAnalyzer"/>, and
    ///         <see cref="GamepadAnalyzer"/>.
    ///     </para>
    ///     <para>
    ///         The analyzer itself is responsible for:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>Coordinating device analyzers</description>
    ///             </item>
    ///             <item>
    ///                 <description>Routing token queries to the correct device analyzer</description>
    ///             </item>
    ///             <item>
    ///                 <description>Evaluating cross-device input chords</description>
    ///             </item>
    ///             <item>
    ///                 <description>Providing the unified input facade to higher-level systems</description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         This system belongs to the high-level gameplay input layer
    ///         inside TKingEngine.Modules.Input.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="InputState"/>
    ///         <seealso cref="InputToken"/>
    ///         <seealso cref="InputChord"/>
    ///         <seealso cref="KeyboardAnalyzer"/>
    ///         <seealso cref="MouseAnalyzer"/>
    ///         <seealso cref="GamepadAnalyzer"/>
    ///     </para>
    /// </remarks>
    public sealed class InputAnalyzer
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Logging category assigned to input processing.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier for the analyzer.</i></summary>
        private static readonly string      LogContext  = "Analyzer";

        /// <summary>📦 <i>Keyboard-specific input analyzer.</i></summary>
        private readonly KeyboardAnalyzer keyboard;
        /// <summary>🖱️ <i>Mouse-specific input analyzer.</i></summary>
        private readonly MouseAnalyzer    mouse;
        /// <summary>🎮 <i>Gamepad-specific input analyzer.</i></summary>
        private readonly GamepadAnalyzer  gamepad;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputAnalyzer"/>
        ///     with specialized device analyzers.
        /// </summary>
        /// <param name="state">📦 <i>Input state storage containing current and previous device states.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger instance used for diagnostics.</i></param>
        public InputAnalyzer(
            InputState state,
            ILogger    logger
            )
        {
            keyboard = new KeyboardAnalyzer(state, logger);

            mouse = new MouseAnalyzer(state, logger);

            gamepad = new GamepadAnalyzer(state, logger);

            logger.Debug(
                LogCategory,
                LogContext,
                "InputAnalyzer initialized"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // UPDATE PIPELINE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Updates all specialized device analyzers for the current frame.
        /// </summary>
        /// <param name="delta">⌛ <i>Delta time of the current frame in seconds.</i></param>
        /// <param name="time">⏱️ <i>Accumulated engine runtime in seconds.</i></param>
        internal void Update(
            double delta,
            double time
            )
        {
            keyboard.Update(delta, time);
            mouse.Update(delta, time);
            gamepad.Update(delta, time);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CHORD TRIGGERED
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Updates all specialized device analyzers for the current frame.
        /// </summary>
        /// <param name="delta">⌛ <i>Delta time of the current frame in seconds.</i></param>
        /// <param name="time">⏱️ <i>Accumulated engine runtime in seconds.</i></param>
        internal bool IsChordTriggered(InputChord chord)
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
        /// <summary>
        ///     🔼 Checks whether an input token is currently held down.
        /// </summary>
        /// <param name="token">⚙️ <i>The input token to evaluate.</i></param>
        /// <returns>
        ///     <see langword="true"/> if the token is currently held;
        ///     otherwise, <see langword="false"/>.
        /// </returns>
        internal bool IsDown(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard => keyboard.IsDown(token),
                InputDeviceType.Mouse    => mouse.IsDown(token),
                InputDeviceType.Gamepad  => gamepad.IsDown(token),

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Checks whether an input token was pressed during the current frame.
        /// </summary>
        /// <param name="token">⚙️ <i>The input token to evaluate.</i></param>
        /// <returns>
        ///     <see langword="true"/> if the token produced a rising edge;
        ///     otherwise, <see langword="false"/>.
        /// </returns>
        internal bool IsPressed(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard => keyboard.IsPressed(token),
                InputDeviceType.Mouse    => mouse.IsPressed(token),
                InputDeviceType.Gamepad  => gamepad.IsPressed(token),

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔽 Checks whether an input token was released during the current frame.
        /// </summary>
        /// <param name="token">⚙️ <i>The input token to evaluate.</i></param>
        /// <returns>
        ///     <see langword="true"/> if the token produced a falling edge;
        ///     otherwise, <see langword="false"/>.
        /// </returns>
        internal bool IsReleased(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard => keyboard.IsReleased(token),
                InputDeviceType.Mouse    => mouse.IsReleased(token),
                InputDeviceType.Gamepad  => gamepad.IsReleased(token),

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Checks whether an input token has exceeded the long-press threshold.
        /// </summary>
        /// <param name="token">⚙️ <i>The input token to evaluate.</i></param>
        /// <returns>
        ///     <see langword="true"/> if the token is currently long pressed;
        ///     otherwise, <see langword="false"/>.
        /// </returns>
        internal bool IsLongPressed(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard => keyboard.IsLongPressed(token),
                InputDeviceType.Mouse    => mouse.IsLongPressed(token),
                InputDeviceType.Gamepad  => gamepad.IsLongPressed(token),

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚩 Checks whether an input token was double pressed during the current frame.
        /// </summary>
        /// <param name="token">⚙️ <i>The input token to evaluate.</i></param>
        /// <returns>
        ///     <see langword="true"/> if a double press was detected;
        ///     otherwise, <see langword="false"/>.
        /// </returns>
        internal bool IsDoublePressed(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard => keyboard.IsDoublePressed(token),
                InputDeviceType.Mouse    => mouse.IsDoublePressed(token),
                InputDeviceType.Gamepad  => gamepad.IsDoublePressed(token),

                _ => false
            };
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TIMING API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⏱️ Gets the continuous hold duration of an input token.
        /// </summary>
        /// <param name="token">⚙️ <i>The input token to measure.</i></param>
        /// <returns>Hold duration in seconds.</returns>
        /*
        internal double GetHoldTime(InputToken token)
        {
            return token.Device switch
            {
                InputDeviceType.Keyboard => keyboard.GetHoldTime(token),
                InputDeviceType.Mouse => mouse.GetHoldTime(token),
                InputDeviceType.Gamepad => gamepad.GetHoldTime(token),

                _ => 0d
            };
        }
        */
        // ════════════════════════════════════════════════════════════════════════════════
        // MULTI KEY API (CHORD BASED)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎮 Checks whether an input chord was triggered during the current frame.
        /// </summary>
        /// <remarks>
        ///     All modifier tokens must currently be held while the primary token
        ///     must produce a rising edge during the current frame.
        /// </remarks>
        /// <param name="chord">
        ///     ⚙️ <i>The input chord definition to evaluate.</i>
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if all modifiers are held and the primary
        ///     token was pressed; otherwise, <see langword="false"/>.
        /// </returns>
        internal bool IsComboPressed(InputChord chord)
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
        /// <summary>
        ///     🎮 Checks whether an input chord is currently held.
        /// </summary>
        /// <param name="chord">
        ///     ⚙️ <i>The input chord definition to evaluate.</i>
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if all chord tokens are currently held;
        ///     otherwise, <see langword="false"/>.
        /// </returns>
        internal bool IsComboHeld(InputChord chord)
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
        /// <summary>
        ///     🎮 Checks whether an input chord was released during the current frame.
        /// </summary>
        /// <remarks>
        ///     Modifier tokens must remain held while the primary token produces
        ///     a falling edge during the current frame.
        /// </remarks>
        /// <param name="chord">
        ///     ⚙️ <i>The input chord definition to evaluate.</i>
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if all modifiers are held and the primary
        ///     token was released; otherwise, <see langword="false"/>.
        /// </returns>
        internal bool IsComboReleased(InputChord chord)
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
        /// <summary>
        /// 
        /// </summary>
        /// <param name="chord"></param>
        /// <returns></returns>
        internal bool IsComboDoublePressed(InputChord chord)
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
        /// <summary>
        /// 
        /// </summary>
        /// <param name="chord"></param>
        /// <returns></returns>
        internal bool IsComboLongPressed(InputChord chord)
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
        /// <summary>
        ///     🎮 Gets the processed value of a gamepad axis.
        /// </summary>
        /// <param name="axis">⚙️ <i>Target gamepad axis.</i></param>
        /// <param name="deadzone">
        ///     ⚙️ <i>Deadzone threshold used to filter analog drift.</i>
        /// </param>
        /// <returns>
        ///     Filtered axis value within the range [-1.0, 1.0].
        /// </returns>
        internal double GetAxis(
            GamepadAxis axis,
            double      deadzone = InputConstants.DefaultDeadzone
            )
        {
            return gamepad.GetAxis(axis, deadzone);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // GAMEPAD STICK API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🕹️ Gets the processed left analog stick vector.
        /// </summary>
        /// <param name="deadzone">⚙️ <i>Radial deadzone threshold.</i></param>
        /// <param name="curve">⚙️ <i>Exponential response curve factor.</i></param>
        /// <returns>Processed left-stick vector.</returns>
        internal Vec2F<double> GetLeftStick(
            double deadzone = InputConstants.DefaultDeadzone,
            double curve    = 1.8
            )
        {
            return gamepad.GetLeftStick(
                deadzone,
                curve
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🕹️ Gets the processed right analog stick vector.
        /// </summary>
        /// <param name="deadzone">⚙️ <i>Radial deadzone threshold.</i></param>
        /// <param name="curve">⚙️ <i>Exponential response curve factor.</i></param>
        /// <returns>Processed right-stick vector.</returns>
        internal Vec2F<double> GetRightStick(
            double deadzone = InputConstants.DefaultDeadzone,
            double curve    = 1.8
            )
        {
            return gamepad.GetRightStick(
                deadzone,
                curve
            );
        }
    }
}
