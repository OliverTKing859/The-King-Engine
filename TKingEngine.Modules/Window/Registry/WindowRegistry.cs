using TKingEngine.API.Module.Window;

using TKingEngine.Internal.Window;

using TKingEngine.Modules.Window.Instance;

namespace TKingEngine.Modules.Window.Registry
{
    /// <summary>Maps engine-owned window identities to registered instances.</summary>
    /// <remarks>
    ///     The registry does not resolve backends, apply settings, or interpret
    ///     presentation modes. Its factory is supplied by composition and is only
    ///     used to materialize a resource for a newly allocated identity.
    /// </remarks>
    internal sealed class WindowRegistry : IWindowRegistry
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly Func<WindowId, IWindowResource>      _factory;
        private readonly Dictionary<WindowId, WindowInstance> _windows = new();

        private long _nextId;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public IReadOnlyCollection<WindowInstance> Windows
            => _windows.Values;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowRegistry(Func<WindowId, IWindowResource> factory)
        {
            this._factory = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WINDOW REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowInstance Create()
            => Create(_factory);

        public WindowInstance Create(Func<WindowId, IWindowResource> resourceFactory)
        {
            ArgumentNullException.ThrowIfNull(resourceFactory);

            var id       = new WindowId(++_nextId);
            var instance = new WindowInstance(resourceFactory(id), id);

            _windows.Add(id, instance);

            return instance;
        }

        public WindowInstance Get(WindowId id)
            => _windows.TryGetValue(id, out var window)
                ? window
                : throw new KeyNotFoundException(
                    $"Window '{id}' is not registered."
                    );

        public bool TryGet(WindowId id, out WindowInstance? window)
            => _windows.TryGetValue(id, out window);

        /// <summary>Requests closure while retaining the instance in the registry.</summary>
        public bool Close(WindowId id)
        {
            if (!_windows.TryGetValue(id, out var window))
                return false;

            window.RequestClose();

            return true;
        }

        public bool Remove(WindowId id)
        {
            if (!_windows.Remove(id, out var window))
                return false;

            window.Dispose();

            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            foreach (var window in _windows.Values)
                window.Dispose();

            _windows.Clear();
        }
    }
}
