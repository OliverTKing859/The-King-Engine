using TKingEngine.API.Module.Config;
using TKingEngine.Modules.Configuration.Manager;

namespace TKingEngine.Modules.Configuration.Facade;

/// <summary>Controlled public-facing view over the configuration manager.</summary>
internal sealed class ConfigFacade : IConfig
{
    private readonly ConfigManager manager;

    public ConfigFacade(ConfigManager manager)
    {
        this.manager = manager ?? throw new ArgumentNullException(nameof(manager));
    }

    public bool TryGet<TConfig>(out TConfig? configuration)
        where TConfig : class
        => manager.TryGet(out configuration);
}
