using Silk.NET.Input;

using System;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Gamepad;

using TKingEngine.Internal.Input.Sink;

namespace TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Gamepad
{
    /// <summary>
    ///     🎮 <b>Silk.NET backend implementation</b> of a physical gamepad device combining event-driven and polled processing.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Converts native <see cref="IGamepad"/> input into engine-level events dispatched via <see cref="IInputSink"/>.
    ///     </para>
    ///     <para>
    ///         <b>Key responsibilities:</b>
    ///         <list type="bullet">
    ///             <item><description>🎮 <i>Maps digital gamepad buttons to engine gamepad buttons.</i></description></item>
    ///             <item><description>🔄 <i>Polls analog thumbsticks and dispatches axis displacement events.</i></description></item>
    ///             <item><description>🎚️ <i>Converts analog trigger pressure into digital button events using a configurable threshold.</i></description></item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="SilkNetInputDevice"/>
    ///         <seealso cref="SilkNetGamepadConverter"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetGamepadDevice : SilkNetInputDevice
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console and diagnostic logger instance.</i></summary>
        protected               ILogger     Logger        { get; }
        /// <summary>📦 <i>Logging category for gamepad input diagnostics.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier for gamepad operations.</i></summary>
        private static readonly string      LogContext  = "GamepadDevice";

        /// <summary>🎮 <i>Underlying Silk.NET gamepad device handle.</i></summary>
        private readonly IGamepad? gamepad;

        /// <summary>🚩 <i>Digital activation state tracker for the left analog trigger.</i></summary>
        private bool leftTriggerPressed;
        /// <summary>🚩 <i>Digital activation state tracker for the right analog trigger.</i></summary>
        private bool rightTriggerPressed;

        // ════════════════════════════════════════════════════════════════════════════════
        // STATE CACHE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Cached X-axis position for the left analog thumbstick.</i></summary>
        private double lastLX;
        /// <summary>📦 <i>Cached Y-axis position for the left analog thumbstick.</i></summary>
        private double lastLY;
        /// <summary>📦 <i>Cached X-axis position for the right analog thumbstick.</i></summary>
        private double lastRX;
        /// <summary>📦 <i>Cached Y-axis position for the right analog thumbstick.</i></summary>
        private double lastRY;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎚️ Gets or sets the threshold used to convert analog trigger pressure into digital button events.
        /// </summary>
        /// <value>A threshold value in the range <c>[0.0, 1.0]</c>.</value>
        public double           TriggerThreshold { get; set; } = 0.5f;

        /// <inheritdoc />
        public override string Name        => gamepad?.Name ?? "No Gamepad";
        /// <inheritdoc />
        public override bool   IsConnected => gamepad is not null;


        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetGamepadDevice"/> class
        ///     using the provided Silk.NET input context and engine logger.
        /// </summary>
        /// <param name="context">🧭 <i>Silk.NET input context providing hardware gamepad access.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger instance for diagnostic logging.</i></param>
        internal SilkNetGamepadDevice(
            IInputContext context,
            ILogger       logger
            ) : base(logger)
        {
            gamepad = context.Gamepads.Count > 0 
                ? context.Gamepads[0] : null;

            Logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INITIALIZE
        // ════════════════════════════════════════════════════════════════════════════════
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

        // ════════════════════════════════════════════════════════════════════════════════
        // EVENT REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override void RegisterEvents(IInputSink sink)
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

        // ════════════════════════════════════════════════════════════════════════════════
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

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT POLLING (ANALOG + TRIGGERS)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override void Poll(IInputSink sink)
        {
            if (gamepad is null)
                return;

            // ═══ ANALOG STICKS
            var sticks = gamepad.Thumbsticks;

            if (sticks.Count >= 2)
            {
                if (Math.Abs(sticks[0].X - lastLX) > 0.001)
                {
                    lastLX = sticks[0].X;
                    sink.OnGamepadAxis(
                        GamepadAxis.LeftStickX,
                        (float)lastLX
                    );
                }

                if (Math.Abs(sticks[0].Y - lastLY) > 0.001)
                {
                    lastLY = sticks[0].Y;
                    sink.OnGamepadAxis(
                        GamepadAxis.LeftStickY,
                        (float)lastLY
                    );
                }

                if (Math.Abs(sticks[1].X - lastRX) > 0.001)
                {
                    lastRX = sticks[1].X;
                    sink.OnGamepadAxis(
                        GamepadAxis.RightStickX,
                        (float)lastRX
                    );
                }

                if (Math.Abs(sticks[1].Y - lastRY) > 0.001)
                {
                    lastRY = sticks[1].Y;
                    sink.OnGamepadAxis(
                        GamepadAxis.RightStickY,
                        (float)lastRY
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

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERNAL HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 <i>Converts analog trigger pressure into digital button events using threshold evaluation.</i></summary>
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

        // ════════════════════════════════════════════════════════════════════════════════
        // GAMEPAD EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 <i>Handles raw digital gamepad button press events.</i></summary>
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

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 <i>Handles raw digital gamepad button release events.</i></summary>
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
