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
    internal sealed class InputAction : IInputAction
    {        
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⚙️ <i>Threshold used to filter small floating-point noise from axis input.</i></summary>
        private const double AxisChangeEpsilon = 0.001;

        /// <summary>📦 <i>Stores all digital button-based input bindings.</i></summary>
        private readonly List<IInputBinding> buttonBindings = new(4);
        /// <summary>📦 <i>Stores all analog axis-based input bindings.</i></summary>
        private readonly List<IAxisBinding>  axisBindings   = new(2);

        // ════════════════════════════════════════════════════════════════════════════════
        // RUNTIME STATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Previous frame active state used for state transition detection.</i></summary>
        private bool   wasActive;

        /// <summary>📦 Current evaluated active state of this input action.</summary>
        private bool   isActive;

        /// <summary>📦 Last evaluated axis value used for epsilon change thresholds.</summary>
        private double lastAxisValue;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Unique identifier name of this input action.</summary>
        public string          Name     { get; }
        /// <summary>🏷️ Behavioral evaluation type assigned to this action.</summary>
        public InputActionType Type     { get; }
        /// <summary>🚩 Indicates whether this action was consumed during the current evaluation frame.</summary>
        public bool            Consumed { get; private set; }

        /// <summary>🚩 Indicates whether the action is currently active.</summary>
        public bool IsHeld          => isActive;
        /// <summary>🚩 Indicates whether the action became active in the current frame.</summary>
        public bool JustPressed     => isActive && !wasActive;
        /// <summary>🚩 Indicates whether the action became inactive in the current frame.</summary>
        public bool JustReleased    => !isActive && wasActive;
        /// <summary>🚩 Indicates whether a valid double-press gesture was evaluated in the current frame.</summary>
        public bool IsDoublePressed { get; set; }
        /// <summary>🚩 Indicates whether a valid long-press gesture was evaluated in the current frame.</summary>
        public bool IsLongPressed   { get; set; }
        
        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputAction"/> class.
        /// </summary>
        /// <param name="actionName">📄 <i>Unique action identifier.</i></param>
        /// <param name="actionType">🏷️ <i>Behavioral activation model.</i></param>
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
        /// <summary>📦 Marks this input action as consumed for the remainder of the evaluation frame.</summary>
        public void Consume()
            => Consumed = true;

        // ════════════════════════════════════════════════════════════════════════════════
        // RESET
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Clears all event subscriptions while preserving registered bindings and runtime configuration.</summary>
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
        /// <summary>
        ///     ⚙️ Evaluates binding state against current raw hardware inputs.
        /// </summary>
        /// <param name="analyzer">🛠️ <i>Input state analyzer component.</i></param>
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
        /// <summary>
        ///     👋 Evaluates button-based digital bindings.
        /// </summary>
        /// <param name="analyzer">🛠️ <i>Input analyzer context.</i></param>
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
        /// <summary>
        ///     👋 Evaluates analog axis-based bindings.
        /// </summary>
        /// <param name="analyzer">🛠️ <i>Input analyzer context.</i></param>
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
