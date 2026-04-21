using Silk.NET.Input;
using TKingEngine.Abstractions.Engine.Core.EngineDebug;
using TKingEngine.Abstractions.Input.Core;
using TKingEngine.Abstractions.Input.Enums.Gamepad;
using TKingEngine.Infrastructure.Input.SilkNet.Converter.Gamepad;

using EngineInputDevice = TKingEngine.Abstractions.Input.Devices.IInputDevice;

namespace TKingEngine.Infrastructure.Input.SilkNet.Devices
{
    public sealed class GamepadDevice : EngineInputDevice
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══
        private readonly IGamepad? gamepad;
        // ═══
        private IInputSink? sink;
        // ═══
        private readonly ILogger logger;

        public float TriggerThreshold { get; set; } = 0.5f;

        public string Name => gamepad?.Name ?? "No Gamepad";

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
        public void Initialize()
        {
            if (IsConnected)
                logger.Info($"[INPUT] Gamepad initialized: {Name}");
            else
                logger.Info("[INPUT] No gamepad detected (optional)");
        }

        // ════════════════════════════════════════════════════════════
        // REGISTER EVENTS
        // ════════════════════════════════════════════════════════════
        public void RegisterEvents(IInputSink sink)
        {
            if (gamepad is null) return;

            this.sink = sink;
            gamepad.ButtonDown += OnButtonDown;
            gamepad.ButtonUp += OnButtonUp;
        }

        public void UnregisterEvents()
        {
            if (gamepad is null) return;

            gamepad.ButtonDown -= OnButtonDown;
            gamepad.ButtonUp -= OnButtonUp;
        }

        // ════════════════════════════════════════════════════════════
        // POLL
        // ════════════════════════════════════════════════════════════
        public void Poll(IInputSink sink)
        {
            if (gamepad is null) return;

            // ═══ Poll analog sticks (left and right)
            var thumbsticks = gamepad.Thumbsticks;
            if (thumbsticks.Count >= 2)
            {
                sink.OnGamepadAxis(GamepadAxis.LeftStickX, thumbsticks[0].X);
                sink.OnGamepadAxis(GamepadAxis.LeftStickY, thumbsticks[0].Y);
                sink.OnGamepadAxis(GamepadAxis.RightStickX, thumbsticks[1].X);
                sink.OnGamepadAxis(GamepadAxis.RightStickY, thumbsticks[1].Y);
            }

            // ═══ Poll triggers (can be used as analog values or digital buttons)
            var triggers = gamepad.Triggers;
            if (triggers.Count >= 2)
            {
                var left = triggers[0].Position;
                var right = triggers[1].Position;

                // ═══ Store raw analog trigger values (0.0 to 1.0)
                sink.OnGamepadAxis(GamepadAxis.LeftTrigger, left);
                sink.OnGamepadAxis(GamepadAxis.RightTrigger, right);

                // ═══ Treat triggers as digital buttons based on threshold
                if (triggers[0].Position >= TriggerThreshold)
                    sink.OnGamepadButtonDown(GamepadButton.LeftTrigger);
                else
                    sink.OnGamepadButtonUp(GamepadButton.LeftTrigger);

                if (triggers[1].Position >= TriggerThreshold)
                    sink.OnGamepadButtonDown(GamepadButton.RightTrigger);
                else
                    sink.OnGamepadButtonUp(GamepadButton.RightTrigger);
            }
        }

        // ════════════════════════════════════════════════════════════
        // GAMEPAD BUTTON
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
        public void Dispose()
        {
            UnregisterEvents();
        }
    }
}