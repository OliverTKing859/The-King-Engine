using TKingEngine.Internal.Window.Context.InputContext;
using TKingEngine.Internal.Window.Device;

namespace TKingEngine.Internal.Window
{
    /// <summary>Backend-neutral ownership boundary for one concrete window resource.</summary>
    internal interface IWindowResource : IDisposable
    {
        IWindowDevice Device { get; }
        IWindowContext Context { get; }
    }
}
