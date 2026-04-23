using Silk.NET.Input;

using System.Collections.Generic;

using TKingEngine.Abstractions.Engine.Core.EngineDebug;
using TKingEngine.Infrastructure.Input.SilkNet.Devices;

using IInputDevice = TKingEngine.Abstractions.Input.Devices.IInputDevice;

namespace TKingEngine.Infrastructure.Input.SilkNet
{
    public static class SilkNetInputFactory
    {
        public static IReadOnlyList<IInputDevice> Create(
            IInputContext context,
            ILogger logger
            )
        {
            return new List<IInputDevice>
            {
                new KeyboardDevice(context, logger),
                new MouseDevice(context, logger),
                new GamepadDevice(context, logger)
            };
        }
    }
}
