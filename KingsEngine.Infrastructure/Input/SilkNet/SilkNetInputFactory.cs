using Silk.NET.Input;

using System.Collections.Generic;

using TKingEngine.Abstractions.Core.Engine.Logger;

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
            ILogger logger
            )
        {
            logger.Info("[INPUT] Creating Silk.NET input devices");

            return new List<IInputDevice>
            {
                new KeyboardDevice(context, logger),
                new MouseDevice(context, logger),
                new GamepadDevice(context, logger)
            };
        }
    }
}
