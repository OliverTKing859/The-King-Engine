using Silk.NET.Input;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Module.Input.State;
using TKingEngine.Infrastructure.Input.SilkNet.Converter.Keyboard;

namespace TKingEngine.Infrastructure.Input.SilkNet.Devices.Keyboard
{
    /// <summary>
    ///     Engine-level keyboard input device implementation using Silk.NET.
    /// </summary>
    /// <remarks>
    ///     This device translates raw <see cref="IKeyboard"/> events into
    ///     engine-level input events defined in <see cref="Abstractions.Input.Sink"/>.
    /// 
    ///     Responsibilities:
    ///     - Key press and release handling
    ///     - Key mapping via <see cref="KeyConverter"/>
    /// 
    ///     Design:
    ///     This device is fully event-driven and does not require polling.
    /// </remarks>
    public sealed class KeyboardDevice : InputDevice
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Input;
        // ═══ Logging Context
        private static readonly string      LogContext  = "KeyboardDevice";

        // ═══ Silk.Net Device
        private readonly IKeyboard? keyboard;

        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override string Name        => keyboard?.Name ?? "Unknown Keyboard";
        /// <inheritdoc />
        public override bool   IsConnected => keyboard is not null;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates a new keyboard device from the Silk.NET input context.
        /// </summary>
        /// <param name="context">Silk.NET input context providing hardware access.</param>
        /// <param name="logger">Engine logger instance.</param>
        public KeyboardDevice(
            IInputContext context,
            ILogger       logger
            ) : base(logger)
        {
            keyboard = context.Keyboards.Count > 0 
                ? context.Keyboards[0] 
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
                    "Keyboard not detected"
                );

                return;
            }

            logger.Debug(
                LogCategory,
                LogContext,
                $"Keyboard initialized: (backend attached)"
            );
        }

        // ════════════════════════════════════════════════════════════
        // REGISTER EVENTS
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override void RegisterEvents(
            IInputSink sink
            )
        {
            if (keyboard is null)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    "Keyboard event registration skipped (no device)"
                );

                return;
            }

            if (!TryRegister(sink))
                return;

            keyboard.KeyDown += OnKeyDown;
            keyboard.KeyUp   += OnKeyUp;

            logger.Debug(
                LogCategory,
                LogContext,
                "Keyboard events registered"
            );
        }

        /// <inheritdoc />
        public override void UnregisterEvents()
        {
            if (keyboard is null)
                return;

            if (!TryUnregister())
                return;

            keyboard.KeyDown -= OnKeyDown;
            keyboard.KeyUp   -= OnKeyUp;

            logger.Debug(
                LogCategory,
                LogContext,
                "Keyboard events unregistered"
            );
        }

        // ════════════════════════════════════════════════════════════
        // INPUT POLLING (NOT USED)
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override void Poll(IInputSink sink) { } // ═══ Keyboard uses event-driven input

        // ════════════════════════════════════════════════════════════
        // INPUT EVENTS
        // ════════════════════════════════════════════════════════════
        // ═══ Keyboard button input
        private void OnKeyDown(
            IKeyboard keyboard,
            Key key,
            int scancode
            )
        {
            var keyCode = KeyConverter.Convert(
                key
            );

            if (!keyCode.HasValue) return;

            sink?.OnKeyDown(
                keyCode.Value
            );
        }

        private void OnKeyUp(
            IKeyboard kb,
            Key       key,
            int       scancode
            )
        {
            var keyCode = KeyConverter.Convert(
                key
            );

            if (!keyCode.HasValue) return;

            sink?.OnKeyUp(
                keyCode.Value
            );
        }
    }
}
