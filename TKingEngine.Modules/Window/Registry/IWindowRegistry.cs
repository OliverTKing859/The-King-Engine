using TKingEngine.API.Module.Window;

using TKingEngine.Modules.Window.Instance;

namespace TKingEngine.Modules.Window.Registry
{
    /// <summary>Internal registry contract for engine-owned Window instances.</summary>
    internal interface IWindowRegistry : IDisposable
    {
        IReadOnlyCollection<WindowInstance> Windows { get; }
        WindowInstance Create();
        WindowInstance Create(Func<WindowId, TKingEngine.Internal.Window.IWindowResource> resourceFactory);
        WindowInstance Get(WindowId id);
        bool TryGet(WindowId id, out WindowInstance? window);
        bool Close(WindowId id);
        bool Remove(WindowId id);
    }
}
