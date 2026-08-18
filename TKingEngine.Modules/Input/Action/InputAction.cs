using TKingEngine.API.Module.Input.Action.Type;
using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Input.Mapping.Mouse;

using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings;
using TKingEngine.Modules.Input.Bindings.Axis;
using TKingEngine.Modules.Input.Bindings.Gamepad;
using TKingEngine.Modules.Input.Bindings.Keyboard;
using TKingEngine.Modules.Input.Bindings.Mouse;

namespace TKingEngine.Modules.Input.Action
{

    /// <summary>
    ///     🧱 <b>Concrete logical input action</b> that manages registered input bindings
    ///     and evaluates their runtime state.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ The <b>InputAction</b> evaluates either digital button bindings or
    ///         analog axis bindings according to its configured <see cref="Type"/>.
    ///     </para>
    ///
    ///     <para>
    ///         📦 Digital input evaluation tracks the current and previous active states,
    ///         allowing <see cref="IsHeld"/>, <see cref="JustPressed"/>, and
    ///         <see cref="JustReleased"/> to represent state transitions.
    ///     </para>
    ///
    ///     <para>
    ///         🕹️ Axis evaluation combines all registered axis bindings, clamps the resulting
    ///         value to the range from <c>-1</c> to <c>1</c>, and determines whether the action
    ///         is active using an internal change threshold.
    ///     </para>
    ///
    ///     <para>
    ///         📦 <see cref="Reset"/> clears the registered bindings and runtime state.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Implemented contract:</i>
    ///         <seealso cref="IInputAction"/>
    ///     </para>
    /// </remarks>
    internal sealed class InputAction : IInputAction
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⚙️ <i>Threshold used to filter small floating-point changes from axis input.</i></summary>
        private const double AxisChangeEpsilon = 0.001;

        /// <summary>📦 <i>Stores all registered digital button input bindings.</i></summary>
        private readonly List<IInputBinding> buttonBindings = new(4);
        /// <summary>📦 <i>Stores all registered analog axis input bindings.</i></summary>
        private readonly List<IAxisBinding>  axisBindings   = new(2);

        // ════════════════════════════════════════════════════════════════════════════════
        // RUNTIME STATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Previous evaluated active state used for state transition detection.</i></summary>
        private bool   wasActive;
        /// <summary>📦 <i>Current evaluated active state of this input action.</i></summary>
        private bool   isActive;
        /// <summary>📦 <i>Last evaluated axis value used to track the current analog state.</i></summary>
        private double lastAxisValue;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string          Name     { get; }
        /// <inheritdoc />
        public InputActionType Type     { get; }
        /// <inheritdoc />
        public bool            Consumed { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsHeld          => isActive;
        /// <inheritdoc />
        public bool JustPressed     => isActive && !wasActive;
        /// <inheritdoc />
        public bool JustReleased    => !isActive && wasActive;
        /// <inheritdoc />
        public bool IsDoublePressed { get; set; }
        /// <inheritdoc />
        public bool IsLongPressed   { get; set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputAction"/> class
        ///     with the specified name and behavioral evaluation type.
        /// </summary>
        /// <param name="actionName">📄 <i>Unique identifier assigned to the input action.</i></param>
        /// <param name="actionType">🏷️ <i>Behavioral evaluation type assigned to the input action.</i></param>
        public InputAction(
            string          actionName,
            InputActionType actionType
        )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

            Name = actionName;
            Type = actionType;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BINDINGS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void AddKey(params KeyCode[] keys)
        {
            ArgumentNullException.ThrowIfNull(keys);

            buttonBindings.Add(
                new KeyCodeBinding(
                    Type,
                    keys
                )
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void AddMouse(params MouseButton[] buttons)
        {
            ArgumentNullException.ThrowIfNull(buttons);

            buttonBindings.Add(
                new MouseButtonBinding(
                    Type,
                    buttons
                )
            );
        }
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void AddGamepad(params GamepadButton[] buttons)
        {
            ArgumentNullException.ThrowIfNull(buttons);

            buttonBindings.Add(
                new GamepadButtonBinding(
                    Type,
                    buttons
                )
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void AddAxis(GamepadAxis axis)
        {
            axisBindings.Add(
                new AxisBinding(
                    Type,
                    axis
                )
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSUMPTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Consume()
            => Consumed = true;

        // ════════════════════════════════════════════════════════════════════════════════
        // RESET
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Reset()
        {
            Consumed = false;

            wasActive = false;
            isActive  = false;

            lastAxisValue = 0;

            IsDoublePressed = false;
            IsLongPressed = false;

            buttonBindings.Clear();
            axisBindings.Clear();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // EVALUATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Evaluate(IInputAnalyzer analyzer)
        {
            ArgumentNullException.ThrowIfNull(analyzer);

            Consumed = false;

            switch (Type)
            {
                case InputActionType.Axis:
                    EvaluateAxis(analyzer);
                    break;

                default:
                    EvaluateButton(analyzer);
                    break;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BUTTON
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 Evaluates the registered digital button bindings.</summary>
        /// <param name="analyzer">🛠️ <i>Input analyzer used to evaluate button bindings.</i></param>
        private void EvaluateButton(IInputAnalyzer analyzer)
        {
            bool active = false;

            IsDoublePressed = false;
            IsLongPressed   = false;

            for (int i = 0; i < buttonBindings.Count; i++)
            {
                var binding = buttonBindings[i];

                if (!binding.IsTriggered(analyzer))
                    continue;

                active = true;

                switch (binding.TriggerType)
                {
                    case InputActionType.DoublePress:
                        IsDoublePressed = true;
                        break;

                    case InputActionType.LongPress:
                        IsLongPressed = true;
                        break;
                }

                break;
            }

            wasActive = isActive;
            isActive  = active;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // AXIS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🕹️ Evaluates the registered analog axis bindings.</summary>
        /// <param name="analyzer">🛠️ <i>Input analyzer used to evaluate axis bindings.</i></param>
        private void EvaluateAxis(IInputAnalyzer analyzer)
        {
            double value = 0;

            for (int i = 0; i < axisBindings.Count; i++)
                value += axisBindings[i].GetAxis(analyzer);

            value = Math.Clamp(
                value,
                -1d,
                 1d
            );

            bool active = Math.Abs(value) > AxisChangeEpsilon;

            wasActive = isActive;
            isActive  = active;

            lastAxisValue = value;
        }
    }
}
