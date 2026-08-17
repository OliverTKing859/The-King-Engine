using Silk.NET.Input;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Infrastructure.Input.API.SilkNet.Converter.Keyboard;

using TKingEngine.Internal.Input.Sink;

namespace TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Keyboard
{
    /// <summary>
    ///     ⌨️ <b>Silk.NET backend implementation</b> of a physical keyboard input device.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Translates raw <see cref="IKeyboard"/> events into engine-level input signals
    ///         dispatched via <see cref="IInputSink"/>.
    ///     </para>
    ///     <para>
    ///         <b>Key responsibilities:</b>
    ///         <list type="bullet">
    ///             <item><description>⌨️ <i>Translates native Silk.NET key codes into engine key structures.</i></description></item>
    ///             <item><description>🎆 <i>Dispatches event-driven key press and release notifications.</i></description></item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="SilkNetInputDevice"/>
    ///         <seealso cref="SilkNetKeyConverter"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetKeyboardDevice : SilkNetInputDevice
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console and diagnostic logger instance.</i></summary>
        protected               ILogger     Logger        { get; }
        /// <summary>📦 <i>Logging category for keyboard input diagnostics.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier for keyboard operations.</i></summary>
        private static readonly string      LogContext  = "KeyboardDevice";

        /// <summary>⌨️ <i>Underlying Silk.NET keyboard device handle.</i></summary>
        private readonly IKeyboard? keyboard;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override string Name        => keyboard?.Name ?? "Unknown Keyboard";
        /// <inheritdoc />
        public override bool   IsConnected => keyboard is not null;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetKeyboardDevice"/> class
        ///     using the provided Silk.NET input context and engine logger.
        /// </summary>
        /// <param name="context">🧭 <i>Silk.NET input context providing hardware access.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger instance for diagnostic output.</i></param>
        internal SilkNetKeyboardDevice(
            IInputContext context,
            ILogger       logger
            ) : base(logger)
        {
            keyboard = context.Keyboards.Count > 0 
                ? context.Keyboards[0] : null;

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

        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTER EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override void RegisterEvents(IInputSink sink)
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

        // ════════════════════════════════════════════════════════════════════════════════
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

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT POLLING (NOT USED)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public override void Poll(IInputSink sink) { } // ═══ Keyboard uses event-driven input

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 <i>Handles raw key press events and translates them to engine key actions.</i></summary>
        private void OnKeyDown(
            IKeyboard keyboard,
            Key       key,
            int       scancode
            )
        {
            var keyCode = SilkNetKeyConverter.Convert(key);

            if (!keyCode.HasValue) return;

            sink?.OnKeyDown(keyCode.Value);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 <i>Handles raw key release events and translates them to engine key actions.</i></summary>
        private void OnKeyUp(
            IKeyboard kb,
            Key       key,
            int       scancode
            )
        {
            var keyCode = SilkNetKeyConverter.Convert(key);

            if (!keyCode.HasValue) return;

            sink?.OnKeyUp(keyCode.Value);
        }
    }
}
