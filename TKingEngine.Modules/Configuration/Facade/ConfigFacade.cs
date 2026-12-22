using TKingEngine.API.Module.Config;

using TKingEngine.Modules.Configuration.Manager;

namespace TKingEngine.Modules.Configuration.Facade;

/// <summary>Controlled public-facing view over the configuration manager.</summary>
internal sealed class ConfigFacade : IConfig
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly ConfigManager _manager;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ConfigFacade(ConfigManager manager)
    {
        this._manager = manager ?? throw new ArgumentNullException(nameof(manager));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // CONFIGURATION ACCESS
    // ════════════════════════════════════════════════════════════════════════════════
    public bool TryGet<TConfig>(out TConfig? configuration) where TConfig : class
        => _manager.TryGet(out configuration);
}
