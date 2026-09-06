using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Input.Mapping.Mouse;

using TKingEngine.Modules.Input.Analyzer;

namespace TKingEngine.Modules.Input.Action
{
    /// <summary>
    ///     🤝 <b>Input action contract</b> representing a logical input action
    ///     and its evaluated runtime state.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧩 An <b>input action</b> provides a logical abstraction over keyboard,
    ///         mouse, gamepad button, and gamepad axis input bindings.
    ///     </para>
    ///
    ///     <para>
    ///         ⚙️ The action exposes its evaluated state through properties such as
    ///         <see cref="IsHeld"/>, <see cref="JustPressed"/>, <see cref="JustReleased"/>,
    ///         <see cref="IsDoublePressed"/>, and <see cref="IsLongPressed"/>.
    ///         Its accumulated analog magnitude is preserved in <see cref="Value"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🧩 Input sources are registered through the corresponding binding methods:
    ///         <list type="bullet">
    ///             <item>
    ///                 <term><see cref="AddKey"/></term>
    ///                 <description>⌨️ <i>Registers keyboard input bindings.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="AddMouse"/></term>
    ///                 <description>🖱️ <i>Registers mouse button input bindings.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="AddGamepad"/></term>
    ///                 <description>🎮 <i>Registers gamepad button input bindings.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="AddAxis"/></term>
    ///                 <description>🕹️ <i>Registers a gamepad axis binding.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧭 Evaluation is performed through <see cref="Evaluate"/>
    ///         using the supplied <see cref="IInputAnalyzer"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related implementation:</i>
    ///         <seealso cref="InputAction"/>
    ///     </para>
    /// </remarks>
    internal interface IInputAction
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Unique identifier name of this input action.</summary>
        string          Name     { get; }
        /// <summary>🏷️ Behavioral evaluation type assigned to this input action.</summary>
        InputActionType Type     { get; }
        /// <summary>📦 Indicates whether this input action has been consumed during the current evaluation frame.</summary>
        bool            Consumed { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Indicates whether this input action is currently active.</summary>
        bool IsHeld          { get; }
        /// <summary>🚩 Indicates whether this input action became active during the current evaluation.</summary>
        bool JustPressed     { get; }
        /// <summary>🚩 Indicates whether this input action became inactive during the current evaluation.</summary>
        bool JustReleased    { get; }
        /// <summary>🚩 Indicates whether a valid double-press state was evaluated for this input action.</summary>
        bool IsDoublePressed { get; }
        /// <summary>🚩 Indicates whether a valid long-press state was evaluated for this input action.</summary>
        bool IsLongPressed   { get; }
        /// <summary>🕹️ Accumulated analog axis value of this input action, clamped to <c>[-1, 1]</c>.</summary>
        double Value { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // BINDINGS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ Adds one or more keyboard keys as input bindings for this action.</summary>
        /// <param name="keys">⌨️ <i>Keyboard keys associated with the action.</i></param>
        void AddKey(params     KeyCode[]       keys);
        /// <summary>🖱️ Adds one or more mouse buttons as input bindings for this action.</summary>
        /// <param name="buttons">🖱️ <i>Mouse buttons associated with the action.</i></param>
        void AddMouse(params   MouseButton[]   buttons);
        /// <summary>🎮 Adds one or more gamepad buttons as input bindings for this action.</summary>
        /// <param name="buttons">🎮 <i>Gamepad buttons associated with the action.</i></param>
        void AddGamepad(params GamepadButton[] buttons);
        /// <summary>🕹️ Adds a gamepad axis as an analog input binding for this action.</summary>
        /// <param name="axis">🕹️ <i>Gamepad axis associated with the action.</i></param>
        void AddAxis(          GamepadAxis     axis);

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSUMPTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Marks this input action as consumed for the current evaluation frame.</summary>
        void Consume();

        // ════════════════════════════════════════════════════════════════════════════════
        // RESET
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Resets the action state and removes its registered input bindings.</summary>
        void Reset();

        // ════════════════════════════════════════════════════════════════════════════════
        // EVALUATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⚙️ Evaluates the registered input bindings against the current input state.</summary>
        /// <param name="analyzer">🛠️ <i>Input analyzer used to evaluate the registered bindings.</i></param>
        void Evaluate(IInputAnalyzer analyzer);
    }
}