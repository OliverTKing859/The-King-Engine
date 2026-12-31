using TKingEngine.Internal.Window.Device;

namespace TKingEngine.Internal.Window
{
    /// <summary>Backend-neutral ownership boundary for one concrete window resource.</summary>
    public interface IWindowResource : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE CONTRACT
        // ════════════════════════════════════════════════════════════════════════════════
        IWindowDevice  Device  { get; }
        IWindowContext Context { get; }
    }
}
