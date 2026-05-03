using TKingEngine.Abstractions.Input.Enums.Control.Gamepad;
using TKingEngine.Abstractions.Input.Enums.Control.Keyboard;
using TKingEngine.Abstractions.Input.Enums.Control.Mouse;
using TKingEngine.Abstractions.Input.Enums.ActionType;

using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Bindings;
using TKingEngine.Modules.Input.Registry;

namespace TKingEngine.Modules.Input.Actions
{
    /// <summary>
    /// Represents a high-level input abstraction that aggregates multiple
    /// <see cref="InputBinding"/> sources into a semantic gameplay action.
    /// </summary>
    /// <remarks>
    /// This class belongs to the input abstraction layer and is evaluated by
    /// <see cref="InputRegistry"/>.
    /// 
    /// It converts raw device input (keyboard, mouse, gamepad) into engine-level
    /// actions that can be consumed by gameplay systems.
    /// 
    /// Supports multiple input types:
    /// <list type="bullet">
    /// <item>Keyboard input</item>
    /// <item>Mouse input</item>
    /// <item>Gamepad buttons</item>
    /// <item>Gamepad axes</item>
    /// </list>
    /// </remarks>
    public class InputAction
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Threshold used to filter small floating-point noise from axis input
        private const float AxisChangeEpsilon = 0.001f;
        // ═══ Stores all digital(button - based) input bindings
        private readonly List<InputBinding> buttonBindings = new(4);
        // ═══ Stores all analog (axis-based) input bindings
        private readonly List<GamepadAxisBinding> axisBindings = new(2);

        // ══════════════════════════════════════════════════════════
        // STATE CACHE (FRAME DATA)
        // ══════════════════════════════════════════════════════════
        /// <summary>
        /// Previous frame state used for edge detection (pressed/released).
        /// </summary>
        internal bool wasActive;

        /// <summary>
        /// Current evaluated active state of this input action.
        /// </summary>
        internal bool IsActive { get; private set; }

        /// <summary>
        /// Last evaluated axis value for change detection.
        /// </summary>
        internal float lastAxisValue;


        // ══════════════════════════════════════════════════════════
        // CORE PROPERTIES
        // ══════════════════════════════════════════════════════════
        /// <summary>
        /// Unique identifier of this input action.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Defines how this action behaves during evaluation
        /// (e.g. Pressed, Held, Axis).
        /// </summary>
        public InputActionType Type { get; }

        public bool Consumed { get; private set; }

        /// <summary>
        /// Gets all registered input bindings (read-only).
        /// </summary>
        public IReadOnlyList<InputBinding> Bindings => buttonBindings;

        // ════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Triggered when the action becomes active (Pressed/Held transition).
        /// </summary>
        public event Action<InputAction>? Triggered;

        /// <summary>
        /// Triggered when axis input becomes active.
        /// </summary>
        public event Action<InputAction>? AxisStarted;

        /// <summary>
        /// Triggered when axis input becomes inactive.
        /// </summary>
        public event Action<InputAction>? AxisStopped;

        /// <summary>
        /// Triggered when axis value changes significantly.
        /// </summary>
        public event Action<InputAction, float>? AxisChanged;

        // ════════════════════════════════════════════════════════════
        // STATE PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Returns true while the action is active.
        /// </summary>
        public bool IsHeld => IsActive;

        /// <summary>
        /// Returns true only on the frame the action becomes active.
        /// </summary>
        public bool JustPressed => IsActive && !wasActive;

        /// <summary>
        /// Returns true only on the frame the action becomes inactive.
        /// </summary>
        public bool JustReleased => !IsActive && wasActive;

        public bool IsDoublePressed { get; internal set; }
        public bool IsLongPressed { get; internal set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates a new input action instance.
        /// </summary>
        /// <param name="name">Unique action name.</param>
        /// <param name="type">Defines input behavior model.</param>
        public InputAction(string name, InputActionType type = InputActionType.Held)
        {
            Name = name;
            Type = type;
        }

        // ══════════════════════════════════════════════════════════
        // PUBLIC BINDING API
        // ══════════════════════════════════════════════════════════
        /// <summary>
        /// Adds a generic input binding.
        /// </summary>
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

        /// <summary>
        /// Adds a keyboard binding.
        /// </summary>
        public InputAction AddKey(KeyCode key, params KeyCode[] modifiers)
        {
            buttonBindings.Add(new KeyCodeBinding(key, modifiers));
            return this;
        }

        /// <summary>
        /// Adds a mouse binding.
        /// </summary>
        public InputAction AddMouse(MouseButton button, params MouseButton[] modifiers)
        {
            buttonBindings.Add(new MouseButtonBinding(button, modifiers));
            return this;
        }

        /// <summary>
        /// Adds a gamepad button binding.
        /// </summary>
        public InputAction AddGamepad(GamepadButton button, params GamepadButton[] modifiers)
        {
            buttonBindings.Add(new GamepadButtonBinding(button, modifiers));
            return this;
        }

        /// <summary>
        /// Adds a gamepad axis binding.
        /// </summary>
        public InputAction AddAxis(GamepadAxis axis)
        {
            var binding = new GamepadAxisBinding(axis);

            buttonBindings.Add(binding);
            axisBindings.Add(binding);

            return this;
        }

        // ════════════════════════════════════════════════════════════
        // CONSUMED
        // ════════════════════════════════════════════════════════════
        public void Consume()
            => Consumed = true;

        public void ResetConsumption()
            => Consumed = false;

        // ════════════════════════════════════════════════════════════
        // RESET
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Resets all event subscriptions.
        /// </summary>
        public void Reset()
        {
            Triggered = null;
            AxisChanged = null;
            AxisStarted = null;
            AxisStopped = null;
        }

        // ══════════════════════════════════════════════════════════
        // INTERNAL EVALUATION
        // ══════════════════════════════════════════════════════════
        /// <summary>
        /// Evaluates the action using the current input state.
        /// Called by <see cref="InputRegistry"/>.
        /// </summary>
        internal void Evaluate(InputAnalyzer analyzer)
        {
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

        // ══════════════════════════════════════════════════════════
        // PRIVATE: BUTTON LOGIC
        // ══════════════════════════════════════════════════════════
        private void EvaluateButton(InputAnalyzer analyzer)
        {
            bool isActive = false;

            switch (Type)
            {
                case InputActionType.Pressed:
                {
                    foreach (var binding in Bindings)
                    {
                        if (binding.IsPressed(analyzer))
                        {
                            isActive = true;
                            Triggered?.Invoke(this);
                            break;
                        }
                    }

                    break;
                }

                // ════════════════════════════════════════════════════════════
                case InputActionType.Held:
                {
                    foreach (var binding in Bindings)
                    {
                        if (binding.IsHeld(analyzer))
                        {
                            isActive = true;
                            break;
                        }
                    }

                    break;
                }

                // ════════════════════════════════════════════════════════════
                case InputActionType.Released:
                {
                    foreach (var binding in Bindings)
                    {
                        if (binding.IsReleased(analyzer))
                        {
                            isActive = true;
                            Triggered?.Invoke(this);
                            break;
                        }
                    }

                    break;
                }

                // ════════════════════════════════════════════════════════════
                case InputActionType.DoublePress:
                {
                    IsDoublePressed = false;
                    foreach (var binding in Bindings)
                    {
                        if (binding.IsDoublePressed(analyzer))
                        {
                            isActive = true;
                            IsDoublePressed = true;
                            break;
                        }
                    }

                    break;
                }

                // ════════════════════════════════════════════════════════════
                case InputActionType.LongPress:
                {
                    IsLongPressed = false;
                    foreach (var binding in Bindings)
                    {
                        if (binding.IsLongPressed(analyzer))
                        {
                            isActive = true;
                            IsLongPressed = true;
                            break;
                        }
                    }

                    break;
                }

                // ════════════════════════════════════════════════════════════
                default:
                    isActive = false;
                    break;
            }

            wasActive = IsActive;
            IsActive = isActive;
        }

        // ══════════════════════════════════════════════════════════
        // PRIVATE: AXIS LOGIC
        // ══════════════════════════════════════════════════════════
        private void EvaluateAxis(InputAnalyzer analyzer)
        {
            float value = 0f;

            for (int i = 0; i < axisBindings.Count; i++)
                value += axisBindings[i].GetAxis(analyzer);

            value = Math.Clamp(value, -1f, 1f);

            bool isActive = MathF.Abs(value) > AxisChangeEpsilon;

            // ═══ Start event
            if (isActive && !wasActive)
                AxisStarted?.Invoke(this);

            // ═══ Stop event
            if (!isActive && wasActive)
                AxisStopped?.Invoke(this);

            // ═══ Change event
            if (MathF.Abs(value - lastAxisValue) > AxisChangeEpsilon)
                AxisChanged?.Invoke(this, value);

            wasActive = IsActive;
            IsActive = isActive;

            lastAxisValue = value;
        }
    }
}
