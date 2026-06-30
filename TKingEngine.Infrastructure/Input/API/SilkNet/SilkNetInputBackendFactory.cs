using Silk.NET.Input;

using System.Collections.Generic;

using TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Config;
using TKingEngine.Abstractions.Infrastructure.Logger;

using TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Gamepad;
using TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Keyboard;
using TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Mouse;

using IInputDevice = TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Devices.IInputDevice;

namespace TKingEngine.Infrastructure.Input.API.SilkNet
{
    /// <summary>
    ///     ⚙️ Creates engine input device implementations from
    ///     the Silk.NET input context.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This factory acts as the bridge between the native
    ///         Silk.NET input system and the engine input abstraction layer.
    ///     </para>
    ///
    ///     <para>
    ///         Device creation is controlled through
    ///         <see cref="InputDeviceConfig"/>, allowing individual
    ///         hardware categories to be enabled or disabled.
    ///     </para>
    /// </remarks>
    internal static class SilkNetInputBackendFactory
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Input;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext  = "SilkNETFactory";

        // ════════════════════════════════════════════════════════════
        // DEVICE CREATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates all configured engine input devices from
        ///     the specified Silk.NET input context.
        /// </summary>
        /// <param name="context">
        ///     Silk.NET input context used for device access.
        /// </param>
        /// <param name="logger">
        ///     Engine logger used for diagnostics.
        /// </param>
        /// <param name="config">
        ///     Device configuration determining which hardware
        ///     device types should be created.
        /// </param>
        /// <returns>
        ///     A read-only collection containing all successfully
        ///     created engine input devices.
        /// </returns>
        public static IReadOnlyList<IInputDevice> Create(
            IInputContext     context,
            ILogger           logger,
            InputDeviceConfig config
            )
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Creating Silk.NET input devices"
            );

            var devices = new List<IInputDevice>();

            if (config.EnableKeyboard)
            {
                devices.Add(new KeyboardDevice(
                    context,
                    logger
                ));

                logger.Debug(
                    LogCategory,
                    LogContext,
                    "Keyboard device enabled"
                );
            }

            if (config.EnableMouse)
            {
                devices.Add(new MouseDevice(
                    context,
                    logger
                ));

                logger.Debug(
                    LogCategory,
                    LogContext,
                    "Mouse device enabled"
                );
            }

            if (config.EnableGamepad)
            {
                devices.Add(new GamepadDevice(
                    context,
                    logger
                ));

                logger.Debug(
                    LogCategory,
                    LogContext,
                    "Gamepad device enabled"
                );
            }

            return devices;
        }
    }
}
