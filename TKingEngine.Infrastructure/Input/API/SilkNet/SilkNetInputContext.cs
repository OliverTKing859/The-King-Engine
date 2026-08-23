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
        /// <summary>🛠️ <i>Native Silk.NET input context used for device creation.</i></summary>
        public SilkInputContext Native { get; }
        /// <summary>📦 <i>Configuration controlling which input device types are created.</i></summary>
        public InputConfig      Config { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetInputContext"/> class
        ///     by resolving the native Silk.NET input context from the abstract window input context.
        /// </summary>
        /// <param name="windowInputContext">📒 <i>Abstract window input context providing the native Silk.NET input context.</i></param>
        /// <param name="deviceConfig">📦 <i>Configuration controlling the input device types available for creation.</i></param>
        public SilkNetInputContext(
            IWindowInputContext windowInputContext,
            InputConfig         deviceConfig
            )
        {
            ArgumentNullException.ThrowIfNull(windowInputContext);
            ArgumentNullException.ThrowIfNull(deviceConfig);

            var silkNetWindowContext = (SilkNetWindowInputContext)windowInputContext;

            // ═══ Infrastructure seam: cast the abstract window input context
            //     to the native Silk.NET IInputContext.
            Native = silkNetWindowContext.Native;
            Config = deviceConfig;
        }
    }
}
