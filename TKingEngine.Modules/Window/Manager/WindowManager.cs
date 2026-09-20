using TKingEngine.API.Module.Window;
using TKingEngine.Modules.Window.Instance;
using TKingEngine.Modules.Window.Registry;

namespace TKingEngine.Modules.Window.Manager
{
    /// <summary>Orchestrates registered window instances without resolving backends.</summary>
    internal sealed class WindowManager : IDisposable
    {
        private readonly WindowRegistry registry;

        public IReadOnlyCollection<WindowInstance> Windows => registry.Windows;

        public WindowManager(WindowRegistry registry)
        {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        public WindowInstance Create() => registry.Create();

        public WindowInstance Get(WindowId id) => registry.Get(id);

        public bool TryGet(WindowId id, out WindowInstance? window)
            => registry.TryGet(id, out window);

        public bool Close(WindowId id)
        {
            if (!registry.TryGet(id, out WindowInstance? window) || window is null)
                return false;

            window.Facade.Close();
            return true;
        }

        public bool Remove(WindowId id) => registry.Remove(id);

        public void Dispose() => registry.Dispose();
    }
}
