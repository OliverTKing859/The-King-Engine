using TKingEngine.Abstractions.Input.Enums.ActionType;
using TKingEngine.Abstractions.Input.Enums.Gamepad;
using TKingEngine.Abstractions.Input.Enums.Keyboard;
using TKingEngine.Abstractions.Input.Enums.Mouse;
using TKingEngine.Modules.Input.Binding;

namespace TKingEngine.Modules.Input
{
    /// <summary>
    /// Represents a high-level input action that can be triggered by one or more <see cref="InputBinding"/> instances.
    /// </summary>
    /// <remarks>
    /// This class is part of the input abstraction layer and is evaluated by the <see cref="InputRegistry"/>.
    /// It translates raw device input into semantic gameplay actions.
    ///
    /// Supports multiple input sources such as keyboard, mouse, and gamepad.
    /// 
    /// Action types include:
    /// <list type="bullet">
    /// <item><see cref="InputActionType.Pressed"/></item>
    /// <item><see cref="InputActionType.Held"/></item>
    /// <item><see cref="InputActionType.Released"/></item>
    /// <item><see cref="InputActionType.Axis"/></item>
    /// </list>
    /// </remarks>
    public class InputAction
    {
        // ════════════════════════════════════════════════════════════
        // CORE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Unique identifier of the input action.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Defines how this action behaves during evaluation.
        /// </summary>
        public InputActionType Type { get; }

        /// <summary>
        /// List of <see cref="InputBinding"/> instances that can trigger this action.
        /// </summary>
        public List<InputBinding> Bindings { get; } = new();

        // ════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Fired when the action is triggered (Pressed / Held transition).
        /// </summary>
        public event Action<InputAction>? Triggered;

        /// <summary>
        /// Event triggered when the axis value of the action changes (only for <see cref="InputActionType.Axis"/>).
        /// </summary>
        public event Action<InputAction, float>? AxisChanged;

        // ════════════════════════════════════════════════════════════
        // ═══ Internal state caching (Important for performance)
        /// <summary>
        /// Current evaluated state of the action.
        /// </summary>
        internal bool IsActive { get; private set; }

        /// <summary>
        /// Previous frame state cache (used for edge detection).
        /// </summary>
        internal bool wasActive;

        /// <summary>
        /// Cached last axis value to prevent redundant event firing.
        /// </summary>
        internal float lastAxisValue;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="InputAction"/> class.
        /// </summary>
        /// <param name="name">The unique name of the action.</param>
        /// <param name="type">The type of the action (e.g., Pressed, Held, Axis).</param>
        public InputAction(string name, InputActionType type)
        {
            Name = name;
            Type = type;
        }

        // ════════════════════════════════════════════════════════════
        // BINDING API (FLUENT)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Adds a new <see cref="InputBinding"/> to this action.
        /// </summary>
        /// <param name="binding">The binding to add.</param>
        /// <returns>The current instance for fluent API usage.</returns>
        public InputAction Add(InputBinding binding)
        {
            Bindings.Add(binding);
            return this;
        }

        /// <summary>
        /// Adds a keyboard key binding to this action.
        /// </summary>
        /// <param name="key">The primary key to bind.</param>
        /// <param name="modifiers">Optional modifier keys.</param>
        /// <returns>The current instance for fluent API usage.</returns>
        public InputAction AddKey(KeyCode key, params KeyCode[] modifiers)
        {
            Bindings.Add(new KeyCodeBinding(key, modifiers));
            return this;
        }

        /// <summary>
        /// Adds a mouse button binding to this action.
        /// </summary>
        /// <param name="button">The primary mouse button to bind.</param>
        /// <param name="modifiers">Optional modifier mouse buttons.</param>
        /// <returns>The current instance for fluent API usage.</returns>
        public InputAction AddMouse(MouseButton button, params MouseButton[] modifiers)
        {
            Bindings.Add(new MouseButtonBinding(button, modifiers));
            return this;
        }

        /// <summary>
        /// Adds a gamepad button binding to this action.
        /// </summary>
        /// <param name="button">The primary gamepad button to bind.</param>
        /// <param name="modifiers">Optional modifier gamepad buttons.</param>
        /// <returns>The current instance for fluent API usage.</returns>
        public InputAction AddGamepad(GamepadButton button, params GamepadButton[] modifiers)
        {
            Bindings.Add(new GamepadButtonBinding(button, modifiers));
            return this;
        }

        /// <summary>
        /// Adds a gamepad axis binding to this action.
        /// </summary>
        /// <param name="axis">The target gamepad axis.</param>
        /// <returns>The current instance for fluent API usage.</returns>
        public InputAction AddAxis(GamepadAxis axis)
        {
            Bindings.Add(new GamepadAxisBinding(axis));
            return this;
        }

        // ════════════════════════════════════════════════════════════
        // INTERNAL EVALUATION (Called by InputRegistry)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Evaluates the input bindings to determine if the action is active.
        /// This method is called by the <see cref="InputRegistry"/> and should not be called manually.
        /// </summary>
        /// <param name="analyzer">The <see cref="InputAnalyzer"/> to use for evaluating input states.</param>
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

        // ════════════════════════════════════════════════════════════
        // BUTTON LOGIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Evaluates the button bindings to determine if the action is active.
        /// </summary>
        /// <param name="analyzer">The <see cref="InputAnalyzer"/> to use for evaluating input states.</param>
        private void EvaluateButton(InputAnalyzer analyzer)
        {
            bool isActive = false;

            foreach (var binding in Bindings)
            {
                if (Type switch
                {
                    InputActionType.Pressed => binding.IsPressed(analyzer),
                    InputActionType.Held => binding.IsHeld(analyzer),
                    InputActionType.Released => binding.IsReleased(analyzer),
                    _ => false
                })
                {
                    isActive = true;
                    break;
                }
            }

            if (isActive && !wasActive)
                Triggered?.Invoke(this);

            IsActive = isActive;
            wasActive = isActive;
        }

        // ════════════════════════════════════════════════════════════
        // AXIS LOGIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Evaluates the axis bindings to determine the current axis value.
        /// </summary>
        /// <param name="analyzer">The <see cref="InputAnalyzer"/> to use for evaluating input states.</param>
        private void EvaluateAxis(InputAnalyzer analyzer)
        {
            float value = 0f;

            foreach (var binding in Bindings)
                value += binding.GetAxis(analyzer);

            value = Math.Clamp(value, -1f, 1f);

            if (!value.Equals(lastAxisValue))
                AxisChanged?.Invoke(this, value);

            lastAxisValue = value;
        }
    }
}
