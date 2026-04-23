using TKingEngine.Abstractions.Input.Enums.ActionType;
using TKingEngine.Abstractions.Input.Enums.Gamepad;
using TKingEngine.Abstractions.Input.Enums.Keyboard;
using TKingEngine.Abstractions.Input.Enums.Mouse;
using TKingEngine.Modules.Input.Binding;

namespace TKingEngine.Modules.Input
{
    public class InputAction
    {
        // ════════════════════════════════════════════════════════════
        // CORE
        // ════════════════════════════════════════════════════════════
        public string Name { get; }
        public InputActionType Type { get; }

        public List<InputBinding> Bindings { get; } = new();

        // ════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════
        public event Action<InputAction>? Triggered;
        public event Action<InputAction, float>? AxisChanged;

        // ═══ Internal state caching (Important for performance)
        internal bool IsActive { get; private set; }
        internal bool wasActive;
        internal float lastAxisValue;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public InputAction(string name, InputActionType type)
        {
            Name = name;
            Type = type;
        }

        // ════════════════════════════════════════════════════════════
        // BINDING API (FLUENT)
        // ════════════════════════════════════════════════════════════
        public InputAction Add(InputBinding binding)
        {
            Bindings.Add(binding);
            return this;
        }

        public InputAction AddKey(KeyCode key, params KeyCode[] modifiers)
        {
            Bindings.Add(new KeyBinding(key, modifiers));
            return this;
        }

        public InputAction AddMouse(MouseButton button, params MouseButton[] modifiers)
        {
            Bindings.Add(new MouseButtonBinding(button, modifiers));
            return this;
        }

        public InputAction AddGamepad(GamepadButton button, params GamepadButton[] modifiers)
        {
            Bindings.Add(new GamepadButtonBinding(button, modifiers));
            return this;
        }

        public InputAction AddAxis(GamepadAxis axis)
        {
            Bindings.Add(new GamepadAxisBinding(axis));
            return this;
        }

        // ════════════════════════════════════════════════════════════
        // INTERNAL EVALUATION (Called by InputRegistry)
        // ════════════════════════════════════════════════════════════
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