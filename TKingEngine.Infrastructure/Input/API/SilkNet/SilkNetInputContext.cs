using System;
using System.Collections.Generic;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Gamepad;
using TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Keyboard;
using TKingEngine.Infrastructure.Input.API.SilkNet.Devices.Mouse;
using TKingEngine.Infrastructure.Window.API.SilkNet.InputContext;

using TKingEngine.Internal.Input.Backend.Config;
using TKingEngine.Internal.Window.Context.InputContext;

using IInputDeviceCycle = TKingEngine.Internal.Input.Backend.Device.IInputDeviceCycle;

using SilkInputContext  = Silk.NET.Input.IInputContext;

namespace TKingEngine.Infrastructure.Input.API.SilkNet
{
    /// <summary>
    ///     🛠️ Encapsulated <b>Silk.NET input context</b> responsible for creating
    ///     configured input devices from the native input context.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The context forms the infrastructure boundary between the engine's
    ///         abstract window input context and the native <c>Silk.NET.Input</c> context.
    ///     </para>
    ///
    ///     <para>
    ///         It retains the native input context together with the device configuration
    ///         required to create the enabled keyboard, mouse, and gamepad devices.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="SilkNetInputBackend"/>
    ///         <seealso cref="SilkNetKeyboardDevice"/>
    ///         <seealso cref="SilkNetMouseDevice"/>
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
        /// <summary>📦 <i>Input logging category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifying this input context.</i></summary>
        private static readonly string      LogContext  = "SilkNetInputContext";

        /// <summary>🛠️ <i>Native Silk.NET input context used for device creation.</i></summary>
        private readonly SilkInputContext  nativeContext;
        /// <summary>📦 <i>Configuration controlling which input device types are created.</i></summary>
        private readonly InputConfig deviceConfig;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetInputContext"/> class
        ///     by resolving the native Silk.NET input context from the abstract window input context.
        /// </summary>
        /// <param name="windowInputContext">📒 <i>Abstract window input context providing the native Silk.NET input context.</i></param>
        /// <param name="deviceConfig">📦 <i>Configuration controlling the input device types available for creation.</i></param>
        /// <param name="logger">🖨️ <i>Engine diagnostic logger used during device creation.</i></param>
        public SilkNetInputContext(
            IWindowInputContext windowInputContext,
            InputConfig         deviceConfig,
            ILogger             logger
            )
        {
            ArgumentNullException.ThrowIfNull(windowInputContext);
            ArgumentNullException.ThrowIfNull(deviceConfig);
            ArgumentNullException.ThrowIfNull(logger);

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
        ///     🏗️ Creates the configured input devices from the underlying native Silk.NET input context.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Device creation is controlled by the configured device options.
        ///         Only enabled device types are instantiated and added to the returned collection.
        ///     </para>
        ///
        ///     <para>
        ///         The creation order follows the configured device checks:
        ///         <list type="number">
        ///             <item>
        ///                 <term>⌨️ <i>Keyboard</i></term>
        ///                 <description>Created when <see cref="InputConfig.EnableKeyboard"/> is enabled.</description>
        ///             </item>
        ///             <item>
        ///                 <term>🖱️ <i>Mouse</i></term>
        ///                 <description>Created when <see cref="InputConfig.EnableMouse"/> is enabled.</description>
        ///             </item>
        ///             <item>
        ///                 <term>🎮 <i>Gamepad</i></term>
        ///                 <description>Created when <see cref="InputConfig.EnableGamepad"/> is enabled.</description>
        ///             </item>
        ///         </list>
        ///     </para>
        /// </remarks>
        /// <returns>
        ///     Read-only collection containing the configured <see cref="IInputDeviceCycle"/> instances.
        /// </returns>
        public IReadOnlyList<IInputDeviceCycle> CreateDevices()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Creating Silk.NET input devices"
            );

            var devices = new List<IInputDeviceCycle>();

            if (deviceConfig.EnableKeyboard)
            {
                devices.Add(
                    new SilkNetKeyboardDevice(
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
                devices.Add(
                    new SilkNetMouseDevice(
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
                devices.Add(
                    new SilkNetGamepadDevice(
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
    }
}
