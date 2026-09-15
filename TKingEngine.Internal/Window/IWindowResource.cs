using TKingEngine.API.Module.Window;

namespace TKingEngine.Internal.Window
{
    /// <summary>Backend-neutral ownership boundary for one concrete window resource.</summary>
    internal interface IWindowResource : IDisposable
    {
        WindowId Id { get; }
        IWindow Window { get; }
        IWindowContext Context { get; }
    }
}
