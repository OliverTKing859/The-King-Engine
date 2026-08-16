using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings;
using TKingEngine.Modules.Input.Bindings.Axis;
using TKingEngine.Modules.Input.Bindings.Gamepad;
using TKingEngine.Modules.Input.Bindings.Mouse;
using TKingEngine.Modules.Input.Bindings.Keyboard;
using TKingEngine.Modules.Input.Map;

using TKingEngine.API.Input.Mapping.Axis;
using TKingEngine.API.Input.Mapping.Gamepad;
using TKingEngine.API.Input.Mapping.Keyboard;
using TKingEngine.API.Input.Mapping.Mouse;
using TKingEngine.API.Input.Action.Type;
using TKingEngine.API.Input.Action;

namespace TKingEngine.Modules.Input.Action
{
    /// <summary>
    ///     🧱 High-level semantic input action aggregating physical hardware bindings into engine-level events.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Translates raw hardware input into semantic action states, frame transitions, consumption state and optional action events evaluated by the input system.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IInputAction"/>
    ///         <seealso cref="InputActionMap"/>
    ///         <seealso cref="InputActionType"/>
    ///     </para>
    /// </remarks>
    internal sealed class InputAction : IInputAction
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⚙️ <i>Threshold used to filter small floating-point noise from axis input.</i></summary>
        private const double AxisChangeEpsilon                 = 0.001;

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
        private bool   IsActive;

        /// <summary>📦 Last evaluated axis value used for epsilon change thresholds.</summary>
        private double lastAxisValue;

        // ════════════════════════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎆 Triggered when this action transitions into an active state.</summary>
        private event Action<InputAction>? Triggered;
        /// <summary>🎆 Triggered when an analog axis action starts producing dynamic input.</summary>
        private event Action<InputAction>? AxisStarted;
        /// <summary>🎆 Triggered when an analog axis action stops producing dynamic input.</summary>
        private event Action<InputAction>? AxisStopped;
        /// <summary>🎆 Triggered when an analog axis value changes beyond the noise epsilon.</summary>
        private event Action<InputAction, double>? AxisChanged;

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
        public bool IsHeld       =>  IsActive;
        /// <summary>🚩 Indicates whether the action became active in the current frame.</summary>
        public bool JustPressed  =>  IsActive && !wasActive;
        /// <summary>🚩 Indicates whether the action became inactive in the current frame.</summary>
        public bool JustReleased => !IsActive &&  wasActive;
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
            Name = actionName;
            Type = actionType;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IInputAction AddKey(params KeyCode[] keys)
        {
            buttonBindings.Add(
                new KeyCodeBinding(
                    Type,
                    keys
                )
            );

            return this;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IInputAction AddMouse(params MouseButton[] buttons)
        {
            buttonBindings.Add(
                new MouseButtonBinding(
                    Type,
                    buttons
                )
            );

            return this;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IInputAction AddGamepad(params GamepadButton[] buttons)
        {
            buttonBindings.Add(
                new GamepadButtonBinding(
                    Type,
                    buttons
                )
            );

            return this;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IInputAction AddAxis(GamepadAxis axis)
        {
            var binding =
                new AxisBinding(
                Type,
                axis
            );

            axisBindings.Add(binding);

            return this;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSUMPTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Marks this input action as consumed for the remainder of the evaluation frame.</summary>
        public void Consume()
            => Consumed = true;

        /// <summary>🔄 Resets the consumed flag to allow re-evaluation in subsequent passes.</summary>
        public void ResetConsumption()
            => Consumed = false;

        // ════════════════════════════════════════════════════════════════════════════════
        // RESET
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Clears all event subscriptions while preserving registered bindings and runtime configuration.</summary>
        public void Reset()
        {
            Triggered   = null;
            AxisChanged = null;
            AxisStarted = null;
            AxisStopped = null;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERNAL EVALUATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Evaluates binding state against current raw hardware inputs.
        /// </summary>
        /// <param name="analyzer">🛠️ <i>Input state analyzer component.</i></param>
        public void Evaluate(IInputAnalyzer analyzer)
        {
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
        // BUTTON LOGIC
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Evaluates button-based digital bindings.
        /// </summary>
        /// <param name="analyzer">🛠️ <i>Input analyzer context.</i></param>
        private void EvaluateButton(IInputAnalyzer analyzer)
        {
            bool isActive = false;

            // ═══ 📦 Reset per-frame gesture flags before evaluation.
            IsDoublePressed = false;
            IsLongPressed   = false;

            var bindings = buttonBindings;

            for (int i = 0, count = bindings.Count; i < count; i++)
            {
                var binding = bindings[i];

                if (!binding.IsTriggered(analyzer))
                    continue;

                isActive = true;

                // ═══ 📦 Expose specialized gesture state at action level.
                switch (binding.TriggerType)
                {
                    case InputActionType.DoublePress:
                        IsDoublePressed = true;
                        break;

                    case InputActionType.LongPress:
                        IsLongPressed = true;
                        break;
                }

                Triggered?.Invoke(this);

                break;
            }

            wasActive = IsActive;
            IsActive  = isActive;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // AXIS LOGIC
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Evaluates analog axis-based bindings.
        /// </summary>
        /// <param name="analyzer">🛠️ <i>Input analyzer context.</i></param>
        private void EvaluateAxis(IInputAnalyzer analyzer)
        {
            double value = 0;

            var axes = axisBindings;

            for (int i = 0, count = axes.Count; i < count; i++)
                value += axes[i].GetAxis(analyzer);

            value = Math.Clamp(value, -1d, 1d);

            bool isActive = Math.Abs(value) > AxisChangeEpsilon;

            // ═══ Start event
            if (isActive && !wasActive)
                AxisStarted?.Invoke(this);

            // ═══ Stop event
            if (!isActive && wasActive)
                AxisStopped?.Invoke(this);

            // ═══ Change event
            if (Math.Abs(value - lastAxisValue) > AxisChangeEpsilon)
                AxisChanged?.Invoke(this, value);

            wasActive = IsActive;
            IsActive  = isActive;

            lastAxisValue = value;
        }
    }
}
