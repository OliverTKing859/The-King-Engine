using TKingEngine.Modules.Configuration.Registry;
using TKingEngine.Modules.Configuration.State;

namespace TKingEngine.Modules.Configuration.Manager
{
    /// <summary>Provides operations over registered, format-neutral configurations.</summary>
    internal sealed class ConfigManager
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ConfigRegistry _registry;
        private readonly ConfigState    _state;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ConfigManager(ConfigRegistry registry, ConfigState state)
        {
            this._registry = registry ?? throw new ArgumentNullException(nameof(registry));
            this._state    = state    ?? throw new ArgumentNullException(nameof(state));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIGURATION OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        public void Register<TConfig>(TConfig configuration)
            where TConfig : class
        {
            _registry.Register(configuration);
            SynchronizeState();
        }

        public bool TryGet<TConfig>(out TConfig? configuration)
            where TConfig : class
            => _registry.TryGet(out configuration);

        public TConfig Get<TConfig>()
            where TConfig : class
        {
            if (_registry.TryGet(out TConfig? configuration))
                return configuration!;

            throw new KeyNotFoundException(
                $"Configuration type '{typeof(TConfig).FullName}' is not registered."
                );
        }

        public bool Update<TConfig>(TConfig configuration)
            where TConfig : class
        {
            bool updated = _registry.TryUpdate(configuration);
            if (updated)
                SynchronizeState();

            return updated;
        }

        public bool Remove<TConfig>()
            where TConfig : class
        {
            bool removed = _registry.Remove<TConfig>();
            if (removed)
                SynchronizeState();

            return removed;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private void SynchronizeState()
            => _state.SetRegisteredConfigurationCount(_registry.RegisteredTypes.Count);
    }
}
