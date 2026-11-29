using TKingEngine.Infrastructure.Window.Integration.SilkNet.Device;
using TKingEngine.Infrastructure.Window.Backend;

using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Device;
using TKingEngine.Internal.Window.Config;

namespace TKingEngine.Infrastructure.Window.Integration.SilkNet
{
    /// <summary>Owns one technical Silk.NET Window resource behind the backend contract.</summary>
    internal sealed class SilkNetWindowBackend : IWindowBackend
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public IWindowDevice  Device { get; }
        public IWindowContext Context { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public SilkNetWindowBackend(WindowCreationData creation)
        {
            var device = new SilkNetWindowDevice(creation);

            Device  = device;
            Context = device;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE DISPOSAL
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
            => Device.Dispose();
    }
}
