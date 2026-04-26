using Silk.NET.Input;
using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Input.Core;
using TKingEngine.Abstractions.Input.Enums.Gamepad;
using TKingEngine.Infrastructure.Input.SilkNet.Converter.Gamepad;
using EngineInputDevice = TKingEngine.Abstractions.Input.Devices.IInputDevice;

namespace TKingEngine.Infrastructure.Input.SilkNet.Devices.Gamepad
{
    /// <summary>
    /// Engine-level gamepad input device implementation using Silk.NET.
    /// </summary>
    /// <remarks>
    /// This device converts raw <see cref="IGamepad"/> input into
    /// engine-level input events defined in <see cref="Abstractions.Input.Core"/>.
    /// 
    /// Responsibilities:
    /// - Button input mapping (A/B/X/Y, D-Pad, etc.)
    /// - Analog stick processing
    /// - Trigger handling (analog + digital threshold mapping)
    /// 
    /// Design:
    /// This device combines event-driven button input with polling-based analog input.
    /// </remarks>
    public sealed class GamepadDevice : EngineInputDevice
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Silk.Net Device
        private readonly IGamepad? gamepad;
        // ═══ Eengine Input Pipeline
        private IInputSink? sink;
        // ═══ Engine Logger
        private readonly ILogger logger;

        // ════════════════════════════════════════════════════════════
        // DEVICE PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Threshold used to convert analog trigger input into digital button events.
        /// </summary>
        /// <remarks>
        /// Value range: 0.0 - 1.0
        /// Default: 0.5f (standard gamepad activation threshold)
        /// </remarks>
        public float TriggerThreshold { get; set; } = 0.5f;

        /// <inheritdoc />
        public string Name => gamepad?.Name ?? "No Gamepad";

        /// <inheritdoc />
        public bool IsConnected => gamepad is not null;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public GamepadDevice(IInputContext context, ILogger logger)
        {
            gamepad = context.Gamepads.Count > 0 ? context.Gamepads[0] : null;
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // INITIALIZE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Initialize()
        {
            if (!IsConnected)
            {
                logger.Info("[INPUT] No gamepad detected (optional device)");
                return;
            }

            logger.Info($"[INPUT] Gamepad initialized: {Name}");
        }

        // ════════════════════════════════════════════════════════════
        // EVENT REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void RegisterEvents(IInputSink sink)
        {
            if (gamepad is null)
            {
                logger.Warn("[INPUT] Gamepad event registration skipped");
                return;
            }

            this.sink = sink;

            gamepad.ButtonDown += OnButtonDown;
            gamepad.ButtonUp += OnButtonUp;

            logger.Info("[INPUT] Gamepad events registered");
        }

        /// <inheritdoc />
        public void UnregisterEvents()
        {
            if (gamepad is null) return;

            gamepad.ButtonDown -= OnButtonDown;
            gamepad.ButtonUp -= OnButtonUp;

            logger.Info("[INPUT] Gamepad events unregistered");
        }

        // ════════════════════════════════════════════════════════════
        // INPUT POLLING (ANALOG + TRIGGERS)
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Poll(IInputSink sink)
        {
            if (gamepad is null) return;

            // ═══ ANALOG STICKS
            var sticks = gamepad.Thumbsticks;
            if (sticks.Count >= 2)
            {
                sink.OnGamepadAxis(GamepadAxis.LeftStickX, sticks[0].X);
                sink.OnGamepadAxis(GamepadAxis.LeftStickY, sticks[0].Y);
                sink.OnGamepadAxis(GamepadAxis.RightStickX, sticks[1].X);
                sink.OnGamepadAxis(GamepadAxis.RightStickY, sticks[1].Y);
            }

            // ═══ TRIGGERS (ANALOG + DIGITAL MAPPING)
            var triggers = gamepad.Triggers;
            if (triggers.Count >= 2)
            {
                var left = triggers[0].Position;
                var right = triggers[1].Position;

                // ═══ Analog values
                sink.OnGamepadAxis(GamepadAxis.LeftTrigger, left);
                sink.OnGamepadAxis(GamepadAxis.RightTrigger, right);

                // ═══ Digital threshold mapping (important for gameplay actions)
                HandleTriggerButton(left, GamepadButton.LeftTrigger, sink);
                HandleTriggerButton(right, GamepadButton.RightTrigger, sink);
            }
        }

        // ════════════════════════════════════════════════════════════
        // INTERNAL HELPERS
        // ════════════════════════════════════════════════════════════

        /// <summary>
        /// Converts analog trigger input into digital button events using threshold logic.
        /// </summary>
        private void HandleTriggerButton(float value, GamepadButton button, IInputSink sink)
        {
            if (value >= TriggerThreshold)
                sink.OnGamepadButtonDown(button);
            else
                sink.OnGamepadButtonUp(button);
        }

        // ════════════════════════════════════════════════════════════
        // GAMEPAD EVENTS
        // ════════════════════════════════════════════════════════════
        private void OnButtonDown(IGamepad gamepad, Button button)
        {
            var buttonCode = GamepadConverter.Convert(button.Name);
            if (buttonCode.HasValue)
                sink?.OnGamepadButtonDown(buttonCode.Value);
        }

        private void OnButtonUp(IGamepad gamepad, Button button)
        {
            var buttonCode = GamepadConverter.Convert(button.Name);
            if (buttonCode.HasValue)
                sink?.OnGamepadButtonUp(buttonCode.Value);
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Releases all gamepad event bindings and cleans up state.
        /// </summary>
        public void Dispose()
        {
            UnregisterEvents();
        }
    }
}
