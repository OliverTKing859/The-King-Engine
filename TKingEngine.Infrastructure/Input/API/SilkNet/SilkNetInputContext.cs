using System.Collections.Generic;

using TKingEngine.Abstractions.Infrastructure.Input.Backend.Config;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Window.InputContext;

using TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Gamepad;
using TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Keyboard;
using TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Mouse;
using TKingEngine.Infrastructure.Windowing.API.SilkNet.InputContext;

using IInputDeviceBackend =
    TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices.IInputDeviceBackend;

using SilkInputContext =
    Silk.NET.Input.IInputContext;

namespace TKingEngine.Infrastructure.Input.API.SilkNet
{
    /// <summary>
    ///     🛠️ Encapsulated <b>Silk.NET device factory and context wrapper</b> handling native
    ///     device instantiation, callbacks, and hardware lifecycle wiring.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as the strict technical boundary enforcing that native <c>Silk.NET.Input</c> types
    ///         are not exposed outside the infrastructure seam.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="SilkNetInputBackend"/>
    ///         <seealso cref="SilkNetMouseDevice"/>
    ///         <seealso cref="SilkNetKeyboardDevice"/>
    ///         <seealso cref="SilkNetGamepadDevice"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetInputContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "SilkNetInputContext";

        /// <summary>🛠️ <i>Native Silk.NET input context handle.</i></summary>
        private readonly SilkInputContext  nativeContext;
        /// <summary>📦 <i>Configuration determining hardware device creation behavior.</i></summary>
        private readonly InputConfig deviceConfig;

        /// <summary>🖱️ <i>Cached mouse device instance used for delta control capabilities.</i></summary>
        private SilkNetMouseDevice? mouseDevice;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetInputContext"/> class,
        ///     unwrapping abstract window context handles into native Silk.NET interfaces.
        /// </summary>
        /// <param name="windowInputContext">🪟 <i>Window input context to be cast to native Silk.NET handles.</i></param>
        /// <param name="deviceConfig">📦 <i>Configuration flags controlling enabled hardware device types.</i></param>
        /// <param name="logger">🖨️ <i>Engine diagnostic logger instance.</i></param>
        public SilkNetInputContext(
            IWindowInputContext windowInputContext,
            InputConfig   deviceConfig,
            ILogger             logger
            )
        {
            var silkNetWindowContext = (SilkNetWindowInputContext)windowInputContext;

            // ═══ Infrastructure seam: cast the abstract window input context
            //     to the native Silk.NET IInputContext.
            this.nativeContext = silkNetWindowContext.Native;
            this.deviceConfig  = deviceConfig;
            this.logger        = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DEVICE CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Instantiates and registers all configured input devices from the underlying native input context.
        /// </summary>
        /// <returns>Read-only collection of successfully initialized <see cref="IInputDeviceBackend"/> instances.</returns>
        public IReadOnlyList<IInputDeviceBackend> CreateDevices()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Creating Silk.NET input devices"
            );

            var devices = new List<IInputDeviceBackend>();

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

        // ════════════════════════════════════════════════════════════════════════════════
        // DELTA CONTROL
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎯 Returns the initialized mouse device as an <see cref="IInputMouseDeltaResetControl"/> handle.
        /// </summary>
        /// <returns>
        ///     The mouse device delta control interface if initialized; otherwise, <see langword="null"/>.
        /// </returns>
        public IInputMouseDeltaResetControl? GetMouseDeltaControl()
            => mouseDevice;
    }
}
