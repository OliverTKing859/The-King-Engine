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
    private readonly Func<IConfig> configurationProvider;
    private readonly GraphicsConfig defaults;

    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public GraphicsConfigState State { get; } = new();

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public GraphicsConfigurationService(
        Func<IConfig> configurationProvider,
        GraphicsConfig defaults)
    {
        this.configurationProvider = configurationProvider
            ?? throw new ArgumentNullException(nameof(configurationProvider));
        this.defaults = defaults ?? throw new ArgumentNullException(nameof(defaults));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    public GraphicsConfig Prepare()
    {
        bool vsync = defaults.VSync;

        if (configurationProvider().TryGet<IGameConfiguration>(
                out IGameConfiguration? configuration)
            && configuration is not null)
            if (configuration.TryGet("Graphics", "VSync", out bool configuredVSync))
                vsync = configuredVSync;

        State.Set(vsync);
        return new GraphicsConfig { VSync = State.VSync };
    }
}
}
