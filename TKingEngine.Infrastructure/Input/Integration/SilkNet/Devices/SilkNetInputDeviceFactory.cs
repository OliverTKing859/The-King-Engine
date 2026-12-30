using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Input.Backend.Device;

using TKingEngine.Infrastructure.Input.Integration.SilkNet.Devices.Gamepad;
using TKingEngine.Infrastructure.Input.Integration.SilkNet.Devices.Keyboard;
using TKingEngine.Infrastructure.Input.Integration.SilkNet.Devices.Mouse;

namespace TKingEngine.Infrastructure.Input.Integration.SilkNet.Devices
{

    /// <summary>
    ///     🏭 <b>Factory responsible for creating configured Silk.NET input devices.</b>
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The factory encapsulates the construction of concrete Silk.NET input
    ///         device implementations and ensures that only device types enabled by
    ///         the supplied <see cref="SilkNetInputContext"/> configuration are created.
    ///     </para>
    ///
    ///     <para>
    ///         The factory itself does not manage device lifecycle, event registration,
    ///         input polling, or sink registration. These responsibilities remain with
    ///         the created <see cref="IInputDeviceCycle"/> implementations.
    ///     </para>
    ///
    ///     <para>
    ///         🧩 <b>Supported devices:</b>
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>⌨️ <see cref="SilkNetKeyboardDevice"/> when keyboard input is enabled.</description>
    ///             </item>
    ///             <item>
    ///                 <description>🖱️ <see cref="SilkNetMouseDevice"/> when mouse input is enabled.</description>
    ///             </item>
    ///             <item>
    ///                 <description>🎮 <see cref="SilkNetGamepadDevice"/> when gamepad input is enabled.</description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="SilkNetInputContext"/>
    ///         <seealso cref="SilkNetKeyboardDevice"/>
    ///         <seealso cref="SilkNetMouseDevice"/>
    ///         <seealso cref="SilkNetGamepadDevice"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetInputDeviceFactory
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Diagnostic logger used for device factory diagnostics.</i></summary>
        private readonly ILogger _logger;

        /// <summary>📦 <i>Logging category for Silk.NET input device diagnostics.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;

        /// <summary>🧭 <i>Logging context identifier provided by the concrete device implementation.</i></summary>
        private const string LogContext = nameof(SilkNetInputDeviceFactory);

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the
        ///     <see cref="SilkNetInputDeviceFactory"/> class.
        /// </summary>
        /// <param name="logger">
        ///     🖨️ <i>Diagnostic logger used for device creation diagnostics.</i>
        /// </param>
        public SilkNetInputDeviceFactory(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this._logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DEVICE CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Creates the configured Silk.NET input devices from the supplied
        ///     <see cref="SilkNetInputContext"/>.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Device creation is controlled by the configuration stored within
        ///         the supplied input context. Only enabled device types are instantiated
        ///         and added to the returned collection.
        ///     </para>
        ///
        ///     <para>
        ///         The creation order is keyboard, mouse, and gamepad.
        ///         Devices that are disabled by configuration are skipped.
        ///     </para>
        ///
        ///     <para>
        ///         The returned devices are newly created instances. The factory does not
        ///         initialize, register, poll, or dispose the created devices.
        ///     </para>
        /// </remarks>
        /// <param name="context">
        ///     📒 <i>Silk.NET input context containing the native input context
        ///     and device configuration.</i>
        /// </param>
        /// <returns>
        ///     Read-only collection containing the configured
        ///     <see cref="IInputDeviceCycle"/> instances.
        /// </returns>
        public IReadOnlyList<IInputDeviceCycle> CreateDevices(SilkNetInputContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            var devices = new List<IInputDeviceCycle>();

            if (context.Config.EnableKeyboard)
            {
                devices.Add(
                    new SilkNetKeyboardDevice(
                        context.Native,
                        _logger
                        )
                    );

                _logger.Debug(
                    LogCategory,
                    LogContext,
                    "Keyboard device created"
                    );
            }

            if (context.Config.EnableMouse)
            {
                devices.Add(
                    new SilkNetMouseDevice(
                        context.Native,
                        _logger
                        )
                    );

                _logger.Debug(
                    LogCategory,
                    LogContext,
                    "Mouse device created"
                    );
            }

            if (context.Config.EnableGamepad)
            {
                devices.Add(
                    new SilkNetGamepadDevice(
                        context.Native,
                        _logger
                        )
                    );

                _logger.Debug(
                    LogCategory,
                    LogContext,
                    "Gamepad device created"
                    );
            }

            return devices;
        }
    }
}
