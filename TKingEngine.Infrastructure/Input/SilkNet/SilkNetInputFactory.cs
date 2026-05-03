using Silk.NET.Input;

using System.Collections.Generic;

using TKingEngine.Abstractions.Core.Engine.Logger;

using TKingEngine.Infrastructure.Input.SilkNet.Devices;
using TKingEngine.Infrastructure.Input.SilkNet.Devices.Gamepad;
using TKingEngine.Infrastructure.Input.SilkNet.Devices.Keyboard;
using TKingEngine.Infrastructure.Input.SilkNet.Devices.Mouse;

using IInputDevice = TKingEngine.Abstractions.Input.Devices.IInputDevice;

namespace TKingEngine.Infrastructure.Input.SilkNet
{
    /// <summary>
    /// Creates all platform-specific Silk.NET input devices and binds them to the engine abstraction layer.
    /// </summary>
    /// <remarks>
    /// This factory is responsible for constructing all input devices:
    /// Keyboard, Mouse and Gamepad.
    /// 
    /// It acts as the bridge between <see cref="Silk.NET.Input.IInputContext"/>
    /// and the engine input abstraction layer.
    /// </remarks>
    public static class SilkNetInputFactory
    {
        /// <summary>
        /// Creates all available input devices from Silk.NET context.
        /// </summary>
        /// <param name="context">Silk.NET input context.</param>
        /// <param name="logger">Engine logger instance.</param>
        /// <returns>Read-only list of engine input devices.</returns>
        public static IReadOnlyList<IInputDevice> Create(
            IInputContext context,
            ILogger logger,
            InputDeviceConfig config
            )
        {
            logger.Info("[INPUT] Creating Silk.NET input devices");

            var devices = new List<IInputDevice>();

            if (config.EnableKeyboard)
                devices.Add(new KeyboardDevice(context, logger));

            if (config.EnableMouse)
                devices.Add(new MouseDevice(context, logger));

            if (config.EnableGamepad)
                devices.Add(new GamepadDevice(context, logger));

            return devices;
        }
    }
}
