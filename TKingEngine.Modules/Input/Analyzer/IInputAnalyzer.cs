using TKingEngine.API.Module.Input.Mapping.Axis;

using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Modules.Input.Composition.Chord;
using TKingEngine.Modules.Input.Composition.Token;
using TKingEngine.Modules.Input.Constant;

namespace TKingEngine.Modules.Input.Analyzer
{
    /// <summary>
    ///     🎛️ <b>Unified input analysis contract</b> defining the high-level
    ///     input queries exposed by the engine input analysis layer.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <see cref="IInputAnalyzer"/> defines the common analysis API
    ///         used to evaluate individual input tokens, input chords, and
    ///         analog gamepad input.
    ///     </para>
    ///     <para>
    ///         The interface separates the high-level input query contract from
    ///         the device-specific analyzer implementations.
    ///     </para>
    ///     <para>
    ///         Supported input analysis includes:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>Single-token state evaluation</description>
    ///             </item>
    ///             <item>
    ///                 <description>Temporal token evaluation</description>
    ///             </item>
    ///             <item>
    ///                 <description>Input chord evaluation</description>
    ///             </item>
    ///             <item>
    ///                 <description>Gamepad axis processing</description>
    ///             </item>
    ///             <item>
    ///                 <description>Analog stick processing</description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="InputAnalyzer"/>
    ///         <seealso cref="InputToken"/>
    ///         <seealso cref="InputChord"/>
    ///         <seealso cref="GamepadAxis"/>
    ///     </para>
    /// </remarks>
    internal interface IInputAnalyzer
    {
        /// <summary>
        ///     🔄 Updates the input analysis pipeline for the current frame.
        /// </summary>
        /// <param name="delta">⌛ <i>Frame delta time in seconds.</i></param>
        /// <param name="time">⏱️ <i>Accumulated engine runtime in seconds.</i></param>
        void Update(double delta, double time);

        // ════════════════════════════════════════════════════════════════════════════════
        // CHORD TRIGGERED
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎯 Evaluates an input chord according to its configured trigger type.
        /// </summary>
        /// <param name="chord">
        ///     🎼 <i>Input chord definition containing modifiers,
        ///     a primary token, and trigger behavior.</i>
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if the chord satisfies its trigger condition;
        ///     otherwise, <see langword="false"/>.
        /// </returns>
        bool IsChordTriggered(InputChord chord);

        // ════════════════════════════════════════════════════════════════════════════════
        // TOKEN STATE API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔼 Determines whether an input token is currently held.
        /// </summary>
        /// <param name="token">
        ///     🎫 <i>Input token to evaluate.</i>
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if the token is currently held;
        ///     otherwise, <see langword="false"/>.
        /// </returns>
        bool IsDown(InputToken token);

        /// <summary>
        ///     🚩 Determines whether an input token was pressed during the current frame.
        /// </summary>
        /// <param name="token">
        ///     🎫 <i>Input token to evaluate.</i>
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if the token produced a press transition;
        ///     otherwise, <see langword="false"/>.
        /// </returns>
        bool IsPressed(InputToken token);

        /// <summary>
        ///     🔽 Determines whether an input token was released during the current frame.
        /// </summary>
        /// <param name="token">
        ///     🎫 <i>Input token to evaluate.</i>
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if the token produced a release transition;
        ///     otherwise, <see langword="false"/>.
        /// </returns>
        bool IsReleased(InputToken token);

        /// <summary>
        ///     🔁 Determines whether an input token was double pressed during the current frame.
        /// </summary>
        /// <param name="token">
        ///     🎫 <i>Input token to evaluate.</i>
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if a valid double press was detected;
        ///     otherwise, <see langword="false"/>.
        /// </returns>
        bool IsDoublePressed(InputToken token);

        /// <summary>
        ///     ⏳ Determines whether an input token has exceeded the configured
        ///     long-press threshold.
        /// </summary>
        /// <param name="token">
        ///     🎫 <i>Input token to evaluate.</i>
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if the token is currently held beyond the
        ///     long-press threshold; otherwise, <see langword="false"/>.
        /// </returns>
        bool IsLongPressed(InputToken token);

        // ════════════════════════════════════════════════════════════════════════════════
        // MULTI KEY API (CHORD BASED)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎼 Determines whether all tokens contained in an input chord are currently held.
        /// </summary>
        /// <param name="chord">
        ///     🎼 <i>Input chord containing the tokens to evaluate.</i>
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if every chord token is held;
        ///     otherwise, <see langword="false"/>.
        /// </returns>
        bool IsComboHeld(InputChord chord);

        /// <summary>
        ///     🎼 Determines whether an input chord was pressed during the current frame.
        /// </summary>
        /// <param name="chord">
        ///     🎼 <i>Input chord containing modifier and primary tokens.</i>
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if all modifiers are held and the primary
        ///     token was pressed; otherwise, <see langword="false"/>.
        /// </returns>
        bool IsComboPressed(InputChord chord);

        /// <summary>
        ///     🎼 Determines whether an input chord was released during the current frame.
        /// </summary>
        /// <param name="chord">
        ///     🎼 <i>Input chord containing modifier and primary tokens.</i>
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if all modifiers are held and the primary
        ///     token was released; otherwise, <see langword="false"/>.
        /// </returns>
        bool IsComboReleased(InputChord chord);

        /// <summary>
        ///     🔁 Determines whether an input chord was double pressed during the current frame.
        /// </summary>
        /// <param name="chord">
        ///     🎼 <i>Input chord containing modifier and primary tokens.</i>
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if all modifiers are held and the primary
        ///     token was double pressed; otherwise, <see langword="false"/>.
        /// </returns>
        bool IsComboDoublePressed(InputChord chord);

        /// <summary>
        ///     ⏳ Determines whether the primary token of an input chord
        ///     has exceeded the long-press threshold while all modifiers are held.
        /// </summary>
        /// <param name="chord">
        ///     🎼 <i>Input chord containing modifier and primary tokens.</i>
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if all modifiers are held and the primary
        ///     token is long pressed; otherwise, <see langword="false"/>.
        /// </returns>
        bool IsComboLongPressed(InputChord chord);

        // ════════════════════════════════════════════════════════════════════════════════
        // GAMEPAD AXIS API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎚️ Gets a processed gamepad axis value with deadzone filtering.
        /// </summary>
        /// <param name="gamepadAxis">
        ///     🎮 <i>Gamepad axis to evaluate.</i>
        /// </param>
        /// <param name="deadzone">
        ///     🎯 <i>Deadzone threshold used to suppress minor analog drift.</i>
        /// </param>
        /// <returns>
        ///     📤 <i>Processed axis value in the range <c>[-1.0, 1.0]</c>.</i>
        /// </returns>
        double GetAxis(GamepadAxis gamepadAxis, double deadzone = InputConstants.DefaultDeadzone);

        /// <summary>
        ///     🕹️ Gets the processed left analog stick vector.
        /// </summary>
        /// <param name="deadzone">
        ///     🎯 <i>Radial deadzone threshold.</i>
        /// </param>
        /// <param name="curve">
        ///     📈 <i>Exponential response curve factor.</i>
        /// </param>
        /// <returns>
        ///     📤 <i>Processed two-dimensional left-stick vector.</i>
        /// </returns>
        Vec2F<double> GetLeftStick(double deadzone = InputConstants.DefaultDeadzone, double curve = 1.8);

        /// <summary>
        ///     🕹️ Gets the processed right analog stick vector.
        /// </summary>
        /// <param name="deadzone">
        ///     🎯 <i>Radial deadzone threshold.</i>
        /// </param>
        /// <param name="curve">
        ///     📈 <i>Exponential response curve factor.</i>
        /// </param>
        /// <returns>
        ///     📤 <i>Processed two-dimensional right-stick vector.</i>
        /// </returns>
        Vec2F<double> GetRightStick(double deadzone = InputConstants.DefaultDeadzone, double curve = 1.8);
    }
}
