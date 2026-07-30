using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings;

using TKingEngine.Abstractions.Module.Input.Action;
using TKingEngine.Abstractions.Module.Input.Action.Type;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Keyboard;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Mouse;

namespace TKingEngine.Modules.Input.Actions
{
    /// <summary>
    ///     🎮 Represents a high-level input abstraction that aggregates multiple
    ///     <see cref="InputBinding"/> sources into a semantic gameplay action.
    /// </summary>
    /// <remarks>
    ///     📦 This class belongs to the input abstraction layer and is evaluated by
    ///     <see cref="InputRegistry"/>.
    ///
    ///     🔄 It converts raw device input (keyboard, mouse, gamepad) into engine-level
    ///     actions that can be consumed by gameplay systems.
    ///
    ///     🧩 Supports multiple input types:
    ///     <list type="bullet">
    ///         <item>⌨️ Keyboard input</item>
    ///         <item>🖱️ Mouse input</item>
    ///         <item>🎮 Gamepad buttons</item>
    ///         <item>🎮 Gamepad axes</item>
    ///     </list>
    /// </remarks>
    public sealed class InputAction : IInputAction
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ ⚙️ Threshold used to filter small floating-point noise from axis input
        private const double AxisChangeEpsilon                  = 0.001d;
        // ═══ 📦 Stores all digital(button - based) input bindings
        private readonly List<InputBinding> buttonBindings     = new(4);
        // ═══ 📦 Stores all analog (axis-based) input bindings
        private readonly List<GamepadAxisBinding> axisBindings = new(2);

        // ════════════════════════════════════════════════════════════════════════════════
        // STATE CACHE (FRAME DATA)
        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ 📦 Previous frame state used for edge detection (pressed/released)
        internal bool wasActive;

        /// <summary>📦 Current evaluated active state of this input action.</summary>
        internal bool IsActive { get; private set; }

        /// <summary>📦 Last evaluated axis value for change detection.</summary>
        internal double lastAxisValue;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎯 Unique identifier of this input action.</summary>
        public string Name { get; }

        /// <summary>⚙️ Defines how this action behaves during evaluation (Pressed, Held, Axis).</summary>
        public InputActionType Type { get; }

        /// <summary>📦 Indicates whether this action has already been consumed during the current evaluation pass.</summary>
        public bool Consumed { get; private set; }

        /// <summary>⌨️ Gets all registered button input bindings (read-only).</summary>
        public IReadOnlyList<InputBinding> ButtonBindings => buttonBindings;

        /// <summary>🎮 Gets all registered axis input bindings (read-only).</summary>
        public IReadOnlyList<GamepadAxisBinding> AxisBindings => axisBindings;

        // ════════════════════════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚀 Triggered when the action becomes active (Pressed/Held transition).</summary>
        public event Action<InputAction>? Triggered;

        /// <summary>🎮 Triggered when axis input becomes active.</summary>
        public event Action<InputAction>? AxisStarted;

        /// <summary>🎮 Triggered when axis input becomes inactive.</summary>
        public event Action<InputAction>? AxisStopped;

        /// <summary>📈 Triggered when axis value changes significantly.</summary>
        public event Action<InputAction, double>? AxisChanged;

        // ════════════════════════════════════════════════════════════════════════════════
        // STATE PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔥 Returns true while the action is active.</summary>
        public bool IsHeld => IsActive;


        /// <summary>🚀 Returns true only on the activation frame.</summary>
        public bool JustPressed => IsActive && !wasActive;

        /// <summary>⚠️ Returns true only on the deactivation frame.</summary>
        public bool JustReleased => !IsActive && wasActive;

        /// <summary>📦 Indicates whether a valid double-press occurred.</summary>
        public bool IsDoublePressed { get; private set; }

        /// <summary>📦 Indicates whether a valid long-press occurred.</summary>
        public bool IsLongPressed { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Creates a new input action instance.
        /// </summary>
        /// <param name="actionName">Unique action name.</param>
        /// <param name="actionType">Defines input behavior model.</param>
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
        /// <summary>📦 Adds a generic input binding.</summary>
        /// <param name="binding">Binding to add.</param>
        /// <returns>Self for fluent chaining.</returns>
        public InputAction Add(InputBinding binding)
        {
            if (binding is GamepadAxisBinding axis)
                axisBindings.Add(axis);
            else
                buttonBindings.Add(binding);

            return this;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ Adds a keyboard binding.</summary>
        public IInputAction AddKey(
                   KeyCode   key,
            params KeyCode[] modifiers)
        {
            buttonBindings.Add(new KeyCodeBinding(key, modifiers));
            return this;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖱️ Adds a mouse binding.</summary>
        public IInputAction AddMouse(
                   MouseButton   button,
            params MouseButton[] modifiers)
        {
            buttonBindings.Add(new MouseButtonBinding(button, modifiers));
            return this;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎮 Adds a gamepad button binding.</summary>
        public IInputAction AddGamepad(
                   GamepadButton   button,
            params GamepadButton[] modifiers
            )
        {
            buttonBindings.Add(new GamepadButtonBinding(button, modifiers));
            return this;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🕹️ Adds a gamepad Axis binding.</summary>
        public IInputAction AddAxis(GamepadAxis axis)
        {
            var binding = new GamepadAxisBinding(axis);

            axisBindings.Add(binding);

            return this;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSUMPTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Marks this input action as consumed for the current evaluation frame.</summary>
        public void Consume()
            => Consumed = true;

        /// <summary>🔄 Resets the consumption state so the action can be processed again.</summary>
        public void ResetConsumption()
            => Consumed = false;

        // ════════════════════════════════════════════════════════════════════════════════
        // RESET
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Resets all event subscriptions.</summary>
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
        ///     ⚙️ Evaluates the input action using the current input state provided by the analyzer.
        ///     Called once per frame by <see cref="InputRegistry"/>.
        /// </summary>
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
            IsActive = isActive;

            lastAxisValue = value;
        }
    }
}
