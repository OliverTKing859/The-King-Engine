using Silk.NET.Input;

using System;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Infrastructure.Input.Integration.SilkNet.Converter.Keyboard;
using TKingEngine.Infrastructure.Input.Integration.SilkNet.Devices;
using TKingEngine.Internal.Input.Sink;

namespace TKingEngine.Infrastructure.Input.Integration.SilkNet.Devices.Keyboard
{
    /// <summary>
    ///     ⌨️ <b>Silk.NET keyboard input device</b> responsible for translating
    ///     native keyboard events into engine-level input signals.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The device obtains the first available <see cref="IKeyboard"/> from the
    ///         provided Silk.NET input context and uses its event-driven input model
    ///         for keyboard state changes.
    ///     </para>
    ///
    ///     <para>
    ///         Keyboard input is processed through the following responsibilities:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>⌨️ <i>Provides access to the underlying Silk.NET keyboard device.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>⌨️ <i>Converts native Silk.NET key values into engine key codes.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🎆 <i>Forwards key press and release events to the registered input sink.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🔄 <i>Uses event-driven input instead of explicit input polling.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="SilkNetInputDevice"/>
    ///         <seealso cref="SilkNetKeyConverter"/>
    ///         <seealso cref="IInputSink"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetKeyboardDevice : SilkNetInputDevice
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Logging category for keyboard input diagnostics.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier for keyboard operations.</i></summary>
        protected override string           LogContext  => "SilkNetKeyboard";

        /// <summary>⌨️ <i>Underlying Silk.NET keyboard device handle.</i></summary>
        private readonly IKeyboard? _keyboard;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override string Name        => _keyboard?.Name ?? "Unknown Keyboard";
        /// <inheritdoc/>
        public override bool   IsConnected => _keyboard is not null;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetKeyboardDevice"/> class
        ///     using the provided Silk.NET input context and engine logger.
        /// </summary>
        /// <param name="context">🧭 <i>Silk.NET input context providing access to available keyboard devices.</i></param>
        /// <param name="logger">🖨️ <i>Engine logger instance used for keyboard diagnostics.</i></param>
        internal SilkNetKeyboardDevice(
            IInputContext context,
            ILogger       logger
            ) : base(logger)
        {
            ArgumentNullException.ThrowIfNull(context);

            _keyboard = context.Keyboards.Count > 0 
                ? context.Keyboards[0]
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
        /// <inheritdoc/>
        public override void RegisterEvents(IInputSink sink)
        {
            if (_keyboard is null)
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

            _keyboard.KeyDown += OnKeyDown;
            _keyboard.KeyUp   += OnKeyUp;

            logger.Debug(
                LogCategory,
                LogContext,
                "Keyboard events registered"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override void UnregisterEvents()
        {
            if (_keyboard is null)
                return;

            if (!TryUnregister())
                return;

            _keyboard.KeyDown -= OnKeyDown;
            _keyboard.KeyUp   -= OnKeyUp;

            logger.Debug(
                LogCategory,
                LogContext,
                "Keyboard events unregistered"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT POLLING (NOT USED)
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public override void Poll() { } // ═══ Keyboard uses event-driven input

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 Handles a native key press event and forwards the converted key action to the input sink.</summary>
        private void OnKeyDown(
            IKeyboard keyboard,
            Key       key,
            int       scancode
            )
        {
            if (!SilkNetKeyConverter.TryConvert(key, out var keyCode))
                return;

            if (sink is null)
                return;

            sink.OnKeyDown(keyCode);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 Handles a native key release event and forwards the converted key action to the input sink.</summary>
        private void OnKeyUp(
            IKeyboard keyboard,
            Key       key,
            int       scancode
            )
        {
            if (!SilkNetKeyConverter.TryConvert(key, out var keyCode))
                return;

            if (sink is null)
                return;

            sink.OnKeyUp(keyCode);
        }
    }
}
