using TKingEngine.API.Core.Game;
using TKingEngine.API.Module.Config;

using TKingEngine.Internal.Graphics.Config;

using TKingEngine.Modules.Graphics.Config.State;

namespace TKingEngine.Modules.Graphics.Config
{

/// <summary>Owns Graphics configuration interpretation without owning backend runtime state.</summary>
internal sealed class GraphicsConfigurationService
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly Func<IConfig>  _configurationProvider;
    private readonly GraphicsConfig _defaults;

    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public GraphicsConfigState State { get; } = new();

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public GraphicsConfigurationService(
        Func<IConfig>  configurationProvider,
        GraphicsConfig defaults
        )
    {
        this._configurationProvider = configurationProvider
            ?? throw new ArgumentNullException(nameof(configurationProvider));
        this._defaults              = defaults ?? throw new ArgumentNullException(nameof(defaults));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // PREPARE
    // ════════════════════════════════════════════════════════════════════════════════
    public GraphicsConfig Prepare()
    {
        bool vsync = _defaults.VSync;

        if (_configurationProvider().TryGet<IGameConfiguration>(
                out IGameConfiguration? configuration
                )
            && configuration is not null)
            if (configuration.TryGet(
                "Graphics",
                "VSync",
                out bool configuredVSync
                ))
                vsync = configuredVSync;

        State.Set(vsync);

        return new GraphicsConfig { VSync = State.VSync };
    }
}
}
