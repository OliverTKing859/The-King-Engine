using TKingEngine.Abstractions.Module.Input.Action;
using TKingEngine.Abstractions.Module.Input.Action.Type;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse;

using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings;
using TKingEngine.Modules.Input.Bindings.Gamepad;
using TKingEngine.Modules.Input.Bindings.Mouse;
using TKingEngine.Modules.Input.Bindings.Keyboard;

namespace TKingEngine.Modules.Input.Actions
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
    public sealed class InputAction : IInputAction
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⚙️ <i>Threshold used to filter small floating-point noise from axis input.</i></summary>
        private const double AxisChangeEpsilon                 = 0.001;
        /// <summary>📦 <i>Stores all digital button-based input bindings.</i></summary>
        private readonly List<InputBinding> buttonBindings     = new(4);
        /// <summary>📦 <i>Stores all analog axis-based input bindings.</i></summary>
        private readonly List<GamepadAxisBinding> axisBindings = new(2);

        // ════════════════════════════════════════════════════════════════════════════════
        // STATE CACHE (FRAME DATA)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Previous frame active state used for state transition detection.</i></summary>
        internal bool wasActive;

        /// <summary>📦 Current evaluated active state of this input action.</summary>
        internal bool IsActive { get; private set; }

        /// <summary>📦 Last evaluated axis value used for epsilon change thresholds.</summary>
        internal double lastAxisValue;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Unique identifier name of this input action.</summary>
        public string Name { get; }

        /// <summary>🏷️ Behavioral evaluation type assigned to this action.</summary>
        public InputActionType Type { get; }

        /// <summary>🚩 Indicates whether this action was consumed during the current evaluation frame.</summary>
        public bool Consumed { get; private set; }

        /// <summary>⌨️ Collection of registered digital button bindings.</summary>
        public IReadOnlyList<InputBinding>       ButtonBindings => buttonBindings;
        /// <summary>🎮 Collection of registered analog axis bindings.</summary>
        public IReadOnlyList<GamepadAxisBinding> AxisBindings   => axisBindings;

        // ════════════════════════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎆 Triggered when this action transitions into an active state.</summary>
        public event Action<InputAction>?         Triggered;
        /// <summary>🎆 Triggered when an analog axis action starts producing dynamic input.</summary>
        public event Action<InputAction>?         AxisStarted;
        /// <summary>🎆 Triggered when an analog axis action stops producing dynamic input.</summary>
        public event Action<InputAction>?         AxisStopped;
        /// <summary>🎆 Triggered when an analog axis value changes beyond the noise epsilon.</summary>
        public event Action<InputAction, double>? AxisChanged;

        // ════════════════════════════════════════════════════════════════════════════════
        // STATE PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚩 Indicates whether the action is currently active.</summary>
        public bool IsHeld       =>  IsActive;
        /// <summary>🚩 Indicates whether the action became active in the current frame.</summary>
        public bool JustPressed  =>  IsActive && !wasActive;
        /// <summary>🚩 Indicates whether the action became inactive in the current frame.</summary>
        public bool JustReleased => !IsActive &&  wasActive;
        /// <summary>🚩 Indicates whether a valid double-press gesture was evaluated in the current frame.</summary>
        public bool IsDoublePressed { get; private set; }
        /// <summary>🚩 Indicates whether a valid long-press gesture was evaluated in the current frame.</summary>
        public bool IsLongPressed   { get; private set; }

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
        // PUBLIC BINDING API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Adds a binding and automatically categorizes it as either a button or analog axis binding.
        /// </summary>
        /// <param name="binding">📦 <i>The physical binding definition to add.</i></param>
        /// <returns>🧱 <i>Self instance for fluent configuration.</i></returns>
        public InputAction Add(InputBinding binding)
        {
            if (binding is GamepadAxisBinding axis)
                axisBindings.Add(axis);
            else
                buttonBindings.Add(binding);

            return this;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IInputAction AddKey(
                   KeyCode   key,
            params KeyCode[] modifiers)
        {
            buttonBindings.Add(new KeyCodeBinding(key, modifiers));
            return this;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IInputAction AddMouse(
                   MouseButton   button,
            params MouseButton[] modifiers)
        {
            buttonBindings.Add(new MouseButtonBinding(button, modifiers));
            return this;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IInputAction AddGamepad(
                   GamepadButton   button,
            params GamepadButton[] modifiers
            )
        {
            buttonBindings.Add(new GamepadButtonBinding(button, modifiers));
            return this;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IInputAction AddAxis(GamepadAxis axis)
        {
            var binding = new GamepadAxisBinding(axis);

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
        internal void Evaluate(InputAnalyzer analyzer)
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
        // PRIVATE: BUTTON LOGIC
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Evaluates button-based digital bindings.
        /// </summary>
        /// <param name="analyzer">🛠️ <i>Input analyzer context.</i></param>
        private void EvaluateButton(InputAnalyzer analyzer)
        {
            bool isActive = false;

            // ═══ 📦 Reset per-frame timing flags before evaluation
            IsDoublePressed = false;
            IsLongPressed   = false;

            var bindings = buttonBindings;

            switch (Type)
            {
                // ════════════════════════════════════════════════════════════════════════════════
                case InputActionType.Pressed:
                {
                    for (int i = 0, count = bindings.Count; i < count; i++)
                    {
                        if (bindings[i].IsPressed(analyzer))
                        {
                            isActive = true;

                            Triggered?.Invoke(this);

                            break;
                        }
                    }

                    break;
                }

                // ════════════════════════════════════════════════════════════════════════════════
                case InputActionType.Held:
                {
                    for (int i = 0, count = bindings.Count; i < count; i++)
                    {
                        if (bindings[i].IsHeld(analyzer))
                        {
                            isActive = true;
                            break;
                        }
                    }

                    break;
                }

                // ════════════════════════════════════════════════════════════════════════════════
                case InputActionType.Released:
                {
                    for (int i = 0, count = bindings.Count; i < count; i++)
                    {
                        if (bindings[i].IsReleased(analyzer))
                        {
                            isActive = true;

                            Triggered?.Invoke(this);

                            break;
                        }
                    }

                    break;
                }

                // ════════════════════════════════════════════════════════════════════════════════
                case InputActionType.DoublePress:
                {
                    IsDoublePressed = false;

                    for (int i = 0, count = bindings.Count; i < count; i++)
                    {
                        if (bindings[i].IsDoublePressed(analyzer))
                        {
                            isActive = true;
                            IsDoublePressed = true;
                            break;
                        }
                    }

                    break;
                }

                // ════════════════════════════════════════════════════════════════════════════════
                case InputActionType.LongPress:
                {
                    IsLongPressed = false;

                    for (int i = 0, count = bindings.Count; i < count; i++)
                    {
                        if (bindings[i].IsLongPressed(analyzer))
                        {
                            isActive = true;
                            IsLongPressed = true;
                            break;
                        }
                    }

                    break;
                }

                // ════════════════════════════════════════════════════════════════════════════════
                default:
                    isActive = false;
                    break;
            }

            wasActive = IsActive;
            IsActive  = isActive;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRIVATE: AXIS LOGIC
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Evaluates analog axis-based bindings.
        /// </summary>
        /// <param name="analyzer">🛠️ <i>Input analyzer context.</i></param>
        private void EvaluateAxis(InputAnalyzer analyzer)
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
