using Silk.NET.Input;

using System;

using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.State;
using TKingEngine.Abstractions.Module.Input.Converter.Enum.Gamepad;

using TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Gamepad;

namespace TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Gamepad
{
    /// <summary>
    ///     🧠 Hybrid Silk.NET gamepad device (event-driven + polling for analog input).
    /// </summary>
    /// <remarks>
    ///     This device converts raw <see cref="IGamepad"/> input into
    ///     engine-level input events defined in <see cref="Abstractions.Input.Sink"/>.
    /// 
    ///     Responsibilities:
    ///     - Button input mapping (A/B/X/Y, D-Pad, etc.)
    ///     - Analog stick processing
    ///     - Trigger handling (analog + digital threshold mapping)
    /// 
    ///     Design:
    ///     This device combines event-driven button input with polling-based analog input.
    /// </remarks>
    internal sealed class SilkNetGamepadDevice : SilkNetInputDevice
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Input;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext  = "GamepadDevice";

        // ═══ Silk.Net Device
        private readonly IGamepad? gamepad;

        // ═══ Trigger Left
        private bool leftTriggerPressed;
        // ═══ Trigger Right
        private bool rightTriggerPressed;

        // ════════════════════════════════════════════════════════════
        // STATE CACHE
        // ════════════════════════════════════════════════════════════
        private float lastLX;
        private float lastLY;
        private float lastRX;
        private float lastRY;

        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Threshold used to convert analog trigger input into digital button events.
        /// </summary>
        /// <remarks>
        ///     Value range: 0.0 - 1.0
        ///     Default: 0.5f (standard gamepad activation threshold)
        /// </remarks>
        public float           TriggerThreshold { get; set; } = 0.5f;

        /// <inheritdoc />
        public override string Name        => gamepad?.Name ?? "No Gamepad";
        /// <inheritdoc />
        public override bool   IsConnected => gamepad is not null;


        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the gamepad device.
        /// </summary>
        /// <param name="context">
        ///     Silk.NET input context providing access to connected gamepads.
        /// </param>
        /// <param name="logger">
        ///     Engine logger instance.
        /// </param>
        internal SilkNetGamepadDevice(
            IInputContext context,
            ILogger logger
            ) : base(logger)
        {
            gamepad = context.Gamepads.Count > 0 
                ? context.Gamepads[0] 
                : null;
        }

        // ════════════════════════════════════════════════════════════
        // INITIALIZE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override void Initialize()
        {
            if (!IsConnected)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    "No gamepad detected (optional device)"
                );

                return;
            }

            logger.Debug(
                LogCategory,
                LogContext,
                $"Gamepad initialized: (backend attached)"
            );
        }

        // ════════════════════════════════════════════════════════════
        // EVENT REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override void RegisterEvents(
            IInputSink sink
            )
        {
            if (gamepad is null)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                "Gamepad event registration skipped"
                );

                return;
            }

            if (!TryRegister(sink))
                return;

            gamepad.ButtonDown += OnButtonDown;
            gamepad.ButtonUp   += OnButtonUp;

            logger.Debug(
                LogCategory,
                LogContext,
                "Gamepad events registered"
            );
        }

        /// <inheritdoc />
        public override void UnregisterEvents()
        {
            if (gamepad is null)
                return;

            if (!TryUnregister())
                return;

            gamepad.ButtonDown -= OnButtonDown;
            gamepad.ButtonUp   -= OnButtonUp;

            logger.Debug(
                LogCategory,
                LogContext,
                "Gamepad events unregistered"
            );
        }

        // ════════════════════════════════════════════════════════════
        // INPUT POLLING (ANALOG + TRIGGERS)
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override void Poll(
            IInputSink sink
            )
        {
            if (gamepad is null)
                return;

            // ═══ ANALOG STICKS
            var sticks = gamepad.Thumbsticks;

            if (sticks.Count >= 2)
            {
                if (MathF.Abs(sticks[0].X - lastLX) > 0.001f)
                {
                    lastLX = sticks[0].X;
                    sink.OnGamepadAxis(
                        GamepadAxis.LeftStickX,
                        lastLX
                    );
                }

                if (MathF.Abs(sticks[0].Y - lastLY) > 0.001f)
                {
                    lastLY = sticks[0].Y;
                    sink.OnGamepadAxis(
                        GamepadAxis.LeftStickY,
                        lastLY
                    );
                }

                if (MathF.Abs(sticks[1].X - lastRX) > 0.001f)
                {
                    lastRX = sticks[1].X;
                    sink.OnGamepadAxis(
                        GamepadAxis.RightStickX,
                        lastRX
                    );
                }

                if (MathF.Abs(sticks[1].Y - lastRY) > 0.001f)
                {
                    lastRY = sticks[1].Y;
                    sink.OnGamepadAxis(
                        GamepadAxis.RightStickY,
                        lastRY
                    );
                }
            }

            // ═══ TRIGGERS (ANALOG + DIGITAL MAPPING)
            var triggers = gamepad.Triggers;

            if (triggers.Count >= 2)
            {
                var left  = triggers[0].Position;
                var right = triggers[1].Position;

                // ═══ Analog values
                sink.OnGamepadAxis(
                    GamepadAxis.LeftTrigger,
                    left
                );

                sink.OnGamepadAxis(
                    GamepadAxis.RightTrigger,
                    right
                );

                // ═══ Digital threshold mapping (important for gameplay actions)
                HandleTriggerButton(
                    left,
                    ref leftTriggerPressed,
                    GamepadButton.LeftTrigger,
                    sink
                );

                HandleTriggerButton(
                    right,
                    ref rightTriggerPressed,
                    GamepadButton.RightTrigger,
                    sink
                );
            }
        }

        // ════════════════════════════════════════════════════════════
        // INTERNAL HELPERS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Converts analog trigger input into digital button events using threshold logic.
        /// </summary>
        private void HandleTriggerButton(
            float         value,
            ref bool      previousState,
            GamepadButton button,
            IInputSink    sink
            )
        {
            // ═══ Convert analog trigger pressure into digital pressed state
            bool current = value >= TriggerThreshold;

            if (current == previousState)
                return;

            previousState = current;

            if (current)
                sink.OnGamepadButtonDown(
                    button
            );

            else
                sink.OnGamepadButtonUp(
                    button
            );
        }

        // ════════════════════════════════════════════════════════════
        // GAMEPAD EVENTS
        // ════════════════════════════════════════════════════════════
        private void OnButtonDown(
            IGamepad gamepad,
            Button   button
            )
        {
            var buttonCode = SilkNetGamepadConverter.Convert(
                button.Name
            );

            if (buttonCode.HasValue)
                sink?.OnGamepadButtonDown(
                    buttonCode.Value
            );
        }

        private void OnButtonUp(
            IGamepad gamepad,
            Button   button
            )
        {
            var buttonCode = SilkNetGamepadConverter.Convert(
                button.Name
            );

            if (buttonCode.HasValue)
                sink?.OnGamepadButtonUp(
                    buttonCode.Value
            );
        }
    }
}
