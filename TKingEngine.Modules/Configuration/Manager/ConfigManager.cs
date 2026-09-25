using System;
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
        private readonly ConfigRegistry registry;
        private readonly ConfigState state;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
        public ConfigManager(ConfigRegistry registry, ConfigState state)
        {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
            this.state = state ?? throw new ArgumentNullException(nameof(state));
        }

    // ════════════════════════════════════════════════════════════════════════════════
    // METHODS
    // ════════════════════════════════════════════════════════════════════════════════
        public void Register<TConfig>(TConfig configuration)
            where TConfig : class
        {
            registry.Register(configuration);
            SynchronizeState();
        }

        public bool TryGet<TConfig>(out TConfig? configuration)
            where TConfig : class
            => registry.TryGet(out configuration);

        public TConfig Get<TConfig>()
            where TConfig : class
        {
            if (registry.TryGet(out TConfig? configuration))
                return configuration!;

            throw new KeyNotFoundException(
                $"Configuration type '{typeof(TConfig).FullName}' is not registered.");
        }

        public bool Update<TConfig>(TConfig configuration)
            where TConfig : class
        {
            bool updated = registry.TryUpdate(configuration);
            if (updated)
                SynchronizeState();

            return updated;
        }

        public bool Remove<TConfig>()
            where TConfig : class
        {
            bool removed = registry.Remove<TConfig>();
            if (removed)
                SynchronizeState();

            return removed;
        }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ════════════════════════════════════════════════════════════════════════════════
        private void SynchronizeState()
            => state.SetRegisteredConfigurationCount(registry.RegisteredTypes.Count);
    }
}
