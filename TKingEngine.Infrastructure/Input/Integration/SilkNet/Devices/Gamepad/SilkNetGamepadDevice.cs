using Silk.NET.Input;

using System;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input.Mapping.Axis;
using TKingEngine.API.Module.Input.Mapping.Gamepad;
using TKingEngine.Infrastructure.Input.Integration.SilkNet.Converter.Gamepad;
using TKingEngine.Infrastructure.Input.Integration.SilkNet.Devices;
using TKingEngine.Internal.Input.Sink;

namespace TKingEngine.Infrastructure.Input.Integration.SilkNet.Devices.Gamepad
{
    /// <summary>
    ///     🎮 <b>Silk.NET gamepad input device</b> responsible for translating
    ///     native gamepad input into engine-level button and axis signals.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The device obtains the first available <see cref="IGamepad"/> from the
    ///         provided Silk.NET input context and combines event-driven processing
    ///         with explicit input polling.
    ///     </para>
    ///
    ///     <para>
    ///         Digital gamepad buttons are processed through native button events,
    ///         while analog thumbsticks and triggers are processed during
    ///         <see cref="Poll"/> execution.
    ///     </para>
    ///
    ///     <para>
    ///         🎚️ <b>Trigger processing:</b>
    ///         Analog trigger positions are forwarded as axis values and additionally
    ///         evaluated against <see cref="TriggerThreshold"/> to produce digital
    ///         trigger button events.
    ///     </para>
    ///
    ///     <para>
    ///         The device processes the following input signals:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>🎮 <i>Digital gamepad button press and release events.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🕹️ <i>Left and right analog thumbstick axis values.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🎚️ <i>Analog left and right trigger axis values.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🎚️ <i>Digital trigger button states derived from the configured pressure threshold.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="SilkNetInputDevice"/>
    ///         <seealso cref="SilkNetGamepadConverter"/>
    ///         <seealso cref="IInputSink"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetGamepadDevice : SilkNetInputDevice
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Logging category for gamepad input diagnostics.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier for gamepad operations.</i></summary>
        protected override string           LogContext  => "SilkNetGamepad";

        /// <summary>🎮 <i>Underlying Silk.NET gamepad device handle.</i></summary>
        private readonly IGamepad? _gamepad;

        /// <summary>🚩 <i>Digital activation state tracker for the left analog trigger.</i></summary>
        private bool _leftTriggerPressed;
        /// <summary>🚩 <i>Digital activation state tracker for the right analog trigger.</i></summary>
        private bool _rightTriggerPressed;

        // ════════════════════════════════════════════════════════════════════════════════
        // STATE CACHE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Cached X-axis position for the left analog thumbstick.</i></summary>
        private double _lastLX;
        /// <summary>📦 <i>Cached Y-axis position for the left analog thumbstick.</i></summary>
        private double _lastLY;
        /// <summary>📦 <i>Cached X-axis position for the right analog thumbstick.</i></summary>
        private double _lastRX;
        /// <summary>📦 <i>Cached Y-axis position for the right analog thumbstick.</i></summary>
        private double _lastRY;
        /// <summary>📦 <i>Cached analog position for the left trigger.</i></summary>
        private double _lastLeftTrigger;
        /// <summary>📦 <i>Cached analog position for the right trigger.</i></summary>
        private double _lastRightTrigger;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎚️ Gets or sets the analog trigger pressure threshold used to produce
        ///     digital trigger button events.
        /// </summary>
        /// <value>A threshold value in the range <c>[0.0, 1.0]</c>.</value>
        public double          TriggerThreshold { get; set; } = 0.5f;

        /// <inheritdoc/>
        public override string Name        => _gamepad?.Name ?? "No Gamepad";
        /// <inheritdoc/>
        public override bool   IsConnected => _gamepad is not null;


        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetGamepadDevice"/> class
        ///     using the provided Silk.NET input context and engine logger.
        /// </summary>
        /// <param name="context">🧭 <i>Silk.NET input context providing access to available gamepad devices.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger instance used for gamepad diagnostics.</i></param>
        internal SilkNetGamepadDevice(
            IInputContext context,
            ILogger       logger
            ) : base(logger)
        {
            ArgumentNullException.ThrowIfNull(context);

            _gamepad = context.Gamepads.Count > 0 
                ? context.Gamepads[0]
                : null;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INITIALIZE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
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
        /// <inheritdoc/>
        public override void RegisterEvents(IInputSink sink)
        {
            if (_gamepad is null)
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

            _gamepad.ButtonDown += OnButtonDown;
            _gamepad.ButtonUp   += OnButtonUp;

            logger.Debug(
                LogCategory,
                LogContext,
                "Gamepad events registered"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override void UnregisterEvents()
        {
            if (_gamepad is null)
                return;

            if (!TryUnregister())
                return;

            _gamepad.ButtonDown -= OnButtonDown;
            _gamepad.ButtonUp   -= OnButtonUp;

            logger.Debug(
                LogCategory,
                LogContext,
                "Gamepad events unregistered"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT POLLING (ANALOG + TRIGGERS)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override void Poll()
        {
            if (_gamepad is null)
                return;

            if (sink is null)
                return;

            // ═══ ANALOG STICKS
            var sticks = _gamepad.Thumbsticks;

            if (sticks.Count >= 2)
            {
                if (Math.Abs(sticks[0].X - _lastLX) > 0.001)
                {
                    _lastLX = sticks[0].X;
                    sink.OnGamepadAxis(
                        GamepadAxis.LeftStickX,
                        (float)_lastLX
                    );
                }

                if (Math.Abs(sticks[0].Y - _lastLY) > 0.001)
                {
                    _lastLY = sticks[0].Y;
                    sink.OnGamepadAxis(
                        GamepadAxis.LeftStickY,
                        (float)_lastLY
                    );
                }

                if (Math.Abs(sticks[1].X - _lastRX) > 0.001)
                {
                    _lastRX = sticks[1].X;
                    sink.OnGamepadAxis(
                        GamepadAxis.RightStickX,
                        (float)_lastRX
                    );
                }

                if (Math.Abs(sticks[1].Y - _lastRY) > 0.001)
                {
                    _lastRY = sticks[1].Y;
                    sink.OnGamepadAxis(
                        GamepadAxis.RightStickY,
                        (float)_lastRY
                    );
                }
            }

            // ═══ TRIGGERS (ANALOG + DIGITAL MAPPING)
            var triggers = _gamepad.Triggers;

            if (triggers.Count >= 2)
            {
                var left  = triggers[0].Position;
                var right = triggers[1].Position;

                // ═══ Analog values are edge-triggered like the stick axes above.
                if (Math.Abs(left - _lastLeftTrigger) > 0.001)
                {
                    _lastLeftTrigger = left;
                    sink.OnGamepadAxis(GamepadAxis.LeftTrigger, left);
                }

                if (Math.Abs(right - _lastRightTrigger) > 0.001)
                {
                    _lastRightTrigger = right;
                    sink.OnGamepadAxis(GamepadAxis.RightTrigger, right);
                }

                // ═══ Digital threshold mapping (important for gameplay actions)
                HandleTriggerButton(
                    left,
                    ref _leftTriggerPressed,
                    GamepadButton.LeftTrigger,
                    sink
                );

                HandleTriggerButton(
                    right,
                    ref _rightTriggerPressed,
                    GamepadButton.RightTrigger,
                    sink
                );
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERNAL HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Converts analog trigger pressure into a digital button state
        ///     using the configured <see cref="TriggerThreshold"/>.
        /// </summary>
        /// <param name="value">🎚️ <i>Current analog trigger pressure.</i></param>
        /// <param name="previousState">📦 <i>Previously evaluated digital trigger state.</i></param>
        /// <param name="button">🎮 <i>Engine gamepad button represented by the trigger.</i></param>
        /// <param name="sink">🧭 <i>Input sink receiving the resulting button event.</i></param>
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
        /// <summary>👋 Handles a native digital gamepad button press event and forwards the converted button action to the input sink.</summary>
        private void OnButtonDown(
            IGamepad gamepad,
            Button   button
            )
        {
            if (!SilkNetGamepadConverter.TryConvert(button.Name, out var buttonCode))
                return;

            if (sink is null)
                return;

            sink.OnGamepadButtonDown(buttonCode);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 Handles a native digital gamepad button release event and forwards the converted button action to the input sink.</summary>
        private void OnButtonUp(
            IGamepad gamepad,
            Button   button
            )
        {
            if (!SilkNetGamepadConverter.TryConvert(button.Name, out var buttonCode))
                return;

            if (sink is null)
                return;

            sink.OnGamepadButtonUp(buttonCode);
        }
    }
}
