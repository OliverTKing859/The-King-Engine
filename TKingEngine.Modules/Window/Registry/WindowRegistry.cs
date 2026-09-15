using TKingEngine.API.Module.Window;
using TKingEngine.Internal.Window;
using TKingEngine.Modules.Window.Instance;

namespace TKingEngine.Modules.Window.Registry
{
    /// <summary>Indexes and owns independent window instances for one composition scope.</summary>
    internal sealed class WindowRegistry : IDisposable
    {
        private readonly Func<WindowId, IWindowResource> factory;
        private readonly Dictionary<WindowId, WindowInstance> windows = new();
        private long nextId;

        public IReadOnlyCollection<WindowInstance> Windows => windows.Values;

        public WindowRegistry(Func<WindowId, IWindowResource> factory)
        {
            this.factory = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public WindowInstance Create()
        {
            var id = new WindowId(++nextId);
            var instance = new WindowInstance(factory(id));
            windows.Add(id, instance);
            return instance;
        }

        public WindowInstance Get(WindowId id)
            => windows.TryGetValue(id, out var window)
                ? window
                : throw new KeyNotFoundException($"Window '{id}' is not registered.");

        public bool TryGet(WindowId id, out WindowInstance? window)
            => windows.TryGetValue(id, out window);

        public bool Close(WindowId id)
        {
            if (!windows.TryGetValue(id, out var window))
                return false;

            window.Window.Close();
            return true;
        }

        public bool Remove(WindowId id)
        {
            if (!windows.Remove(id, out var window))
                return false;

            window.Dispose();
            return true;
        }

        public void Dispose()
        {
            foreach (var window in windows.Values)
                window.Dispose();

            windows.Clear();
        }
    }
}
