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
    ///         ⚙️ The <b>InputAction</b> represents a single logical gameplay action that can
    ///         combine digital button bindings and analog axis bindings at the same time.
    ///         The configured <see cref="Type"/> describes the evaluation semantics of the
    ///         logical action, not the kind of its input sources.
    ///     </para>
    ///
    ///     <para>
    ///         📦 Digital input evaluation tracks the current and previous active states,
    ///         allowing <see cref="IsHeld"/>, <see cref="JustPressed"/>, and
    ///         <see cref="JustReleased"/> to represent state transitions.
    ///     </para>
    ///
    ///     <para>
    ///         🕹️ Axis bindings are always accumulated into <see cref="Value"/>, clamped to
    ///         the range from <c>-1</c> to <c>1</c>. An action is active when any digital
    ///         binding triggers according to <see cref="Type"/> or when the accumulated
    ///         analog magnitude exceeds an internal change threshold. The analog magnitude
    ///         itself is preserved in <see cref="Value"/> instead of being reduced to a
    ///         boolean state.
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
        private readonly List<IInputBinding> _buttonBindings = new(4);
        /// <summary>📦 <i>Stores all registered analog axis input bindings.</i></summary>
        private readonly List<IAxisBinding>  _axisBindings   = new(2);

        // ════════════════════════════════════════════════════════════════════════════════
        // RUNTIME STATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Previous evaluated active state used for state transition detection.</i></summary>
        private bool   _wasActive;
        /// <summary>📦 <i>Current evaluated active state of this input action.</i></summary>
        private bool   _isActive;
        /// <summary>📦 <i>Last evaluated axis value used to track the current analog state.</i></summary>
        private double _lastAxisValue;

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
        public bool IsHeld          => _isActive;
        /// <inheritdoc />
        public bool JustPressed     => _isActive && !_wasActive;
        /// <inheritdoc />
        public bool JustReleased    => !_isActive && _wasActive;
        /// <inheritdoc />
        public bool IsDoublePressed { get; set; }
        /// <inheritdoc />
        public bool IsLongPressed   { get; set; }
        /// <inheritdoc />
        public double Value => _lastAxisValue;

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

            _buttonBindings.Add(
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

            _buttonBindings.Add(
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

            _buttonBindings.Add(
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
            _axisBindings.Add(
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

            _wasActive = false;
            _isActive  = false;

            _lastAxisValue = 0;

            IsDoublePressed = false;
            IsLongPressed = false;

            _buttonBindings.Clear();
            _axisBindings.Clear();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // EVALUATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///         Digital and analog bindings are evaluated together. The action is active
        ///         when any digital binding triggers according to <see cref="Type"/> or when
        ///         the accumulated analog magnitude exceeds <see cref="AxisChangeEpsilon"/>.
        ///         The analog magnitude is always preserved in <see cref="Value"/>.
        ///     </para>
        ///     <para>
        ///         Actions of type <see cref="InputActionType.Axis"/> keep their continuous
        ///         behavior: digital bindings contribute through their held state because an
        ///         <c>Axis</c> trigger type never produces a chord trigger transition.
        ///     </para>
        /// </remarks>
        public void Evaluate(IInputAnalyzer analyzer)
        {
            ArgumentNullException.ThrowIfNull(analyzer);

            Consumed = false;

            IsDoublePressed = false;
            IsLongPressed   = false;

            double value = 0;

            for (int i = 0; i < _axisBindings.Count; i++)
                value += _axisBindings[i].GetAxis(analyzer);

            value = Math.Clamp(
                value,
                -1d,
                 1d
            );

            _lastAxisValue = value;

            bool axisActive = Math.Abs(value) > AxisChangeEpsilon;

            bool buttonActive = Type == InputActionType.Axis
                ? EvaluateAxisButtons(analyzer)
                : EvaluateButtons(analyzer);

            _wasActive = _isActive;
            _isActive  = buttonActive || axisActive;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BUTTONS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 Evaluates the registered digital button bindings.</summary>
        /// <param name="analyzer">🛠️ <i>Input analyzer used to evaluate button bindings.</i></param>
        /// <returns><c>true</c> when any digital binding satisfies its trigger condition.</returns>
        private bool EvaluateButtons(IInputAnalyzer analyzer)
        {
            for (int i = 0; i < _buttonBindings.Count; i++)
            {
                var binding = _buttonBindings[i];

                if (!binding.IsTriggered(analyzer))
                    continue;

                switch (binding.TriggerType)
                {
                    case InputActionType.DoublePress:
                        IsDoublePressed = true;
                        break;

                    case InputActionType.LongPress:
                        IsLongPressed = true;
                        break;
                }

                return true;
            }

            return false;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // AXIS BUTTONS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🕹️ Evaluates digital bindings of a continuous axis action through their held state.</summary>
        /// <param name="analyzer">🛠️ <i>Input analyzer used to evaluate button bindings.</i></param>
        /// <returns><c>true</c> when any digital binding is currently held.</returns>
        private bool EvaluateAxisButtons(IInputAnalyzer analyzer)
        {
            for (int i = 0; i < _buttonBindings.Count; i++)
            {
                if (_buttonBindings[i].IsHeld(analyzer))
                    return true;
            }

            return false;
        }
    }
}
