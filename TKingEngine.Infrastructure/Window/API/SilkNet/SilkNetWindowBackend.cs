using TKingEngine.Infrastructure.Window.API.SilkNet.Devices;
using TKingEngine.Infrastructure.Window.Backend;
using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Internal.Window.Device;

namespace TKingEngine.Infrastructure.Window.API.SilkNet
{
    /// <summary>Owns one Silk.NET native window resource.</summary>
    internal sealed class SilkNetWindowBackend : IWindowBackend
    {
        public IWindowDevice Device { get; }
        public IWindowContext Context { get; }

        public SilkNetWindowBackend(WindowCreationData creation)
        {
            var device = new SilkNetWindowDevice(creation);
            Device = device;
            Context = device;
        }

        public void Dispose() => Device.Dispose();
    }
}
