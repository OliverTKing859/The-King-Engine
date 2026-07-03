using System.Collections.Generic;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Window.InputContext;

using TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Gamepad;
using TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Keyboard;
using TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Mouse;
using TKingEngine.Infrastructure.Windowing.API.SilkNet.InputContext;

using IInputDevice =
    TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices.IInputDevice;

using SilkInputContext =
    Silk.NET.Input.IInputContext;

namespace TKingEngine.Infrastructure.Input.API.SilkNet
{
    /// <summary>
    ///     ⚙️ Contains all Silk.NET specific input code.
    ///     Responsible for device creation, hookup and native callbacks.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This is the ONLY class allowed to reference
    ///         <c>Silk.NET.Input</c> types directly.
    ///     </para>
    ///
    ///     <para>
    ///         <see cref="SilkNetInputBackend"/> delegates to this context.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> (Silk.NET seam)
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetInputContext
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Input;
        // ═══ Logging Context
        private static readonly string      LogContext  = "SilkNetInputContext";

        // ═══ Native Silk.NET input context
        private readonly SilkInputContext  nativeContext;
        // ═══ Device creation configuration
        private readonly InputDeviceConfig deviceConfig;

        // ═══ 🎯 Cached mouse device — exposed as IInputMouseDeltaControl
        private SilkNetMouseDevice? mouseDevice;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes the Silk.NET input context.
        /// </summary>
        /// <param name="windowInputContext">
        ///     Window input context cast to the native Silk.NET
        ///     <c>IInputContext</c> at the infrastructure seam.
        /// </param>
        /// <param name="deviceConfig">
        ///     Controls which hardware device types are enabled.
        /// </param>
        /// <param name="logger">Engine logger for diagnostics.</param>
        public SilkNetInputContext(
            IWindowInputContext windowInputContext,
            InputDeviceConfig   deviceConfig,
            ILogger             logger
            )
        {
            var silkNetWindowContext =
                (SilkNetWindowInputContext)windowInputContext;

            // ═══ Infrastructure seam: cast the abstract window input context
            //     to the native Silk.NET IInputContext.
            this.nativeContext = silkNetWindowContext.Native;
            this.deviceConfig  = deviceConfig;
            this.logger        = logger;
        }

        // ════════════════════════════════════════════════════════════
        // DEVICE CREATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates all configured engine input devices from
        ///     the native Silk.NET input context.
        /// </summary>
        /// <returns>
        ///     Read-only collection of all successfully created devices.
        /// </returns>
        public IReadOnlyList<IInputDevice> CreateDevices()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Creating Silk.NET input devices"
            );

            var devices = new List<IInputDevice>();

            if (deviceConfig.EnableKeyboard)
            {
                devices.Add(new SilkNetKeyboardDevice(
                    nativeContext,
                    logger
                ));

                logger.Debug(
                    LogCategory,
                    LogContext,
                    "Keyboard device enabled"
                );
            }

            if (deviceConfig.EnableMouse)
            {
                devices.Add(new SilkNetMouseDevice(
                    nativeContext,
                    logger
                ));

                logger.Debug(
                    LogCategory,
                    LogContext,
                    "Mouse device enabled"
                );
            }

            if (deviceConfig.EnableGamepad)
            {
                devices.Add(new SilkNetGamepadDevice(
                    nativeContext,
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

        // ════════════════════════════════════════════════════════════════
        // DELTA CONTROL
        // ════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎯 Returns the mouse device as <see cref="IInputMouseDeltaControl"/>.
        ///     Must be called AFTER <see cref="CreateDevices"/>.
        /// </summary>
        public IInputMouseDeltaResetControl? GetMouseDeltaControl()
            => mouseDevice;
    }
}
