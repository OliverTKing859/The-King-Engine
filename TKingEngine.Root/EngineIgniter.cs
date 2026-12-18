using TKingEngine.API.Core.Engine;
using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Root.Logging;

namespace TKingEngine.Root;

/// <summary>Public engine entry that ignites and runs one game runtime.</summary>
/// <remarks>
/// The igniter implements the game-facing startup contract, selects the engine logging
/// baseline, then delegates startup to <see cref="EngineBootstrap"/>.
/// It does not construct module implementations or own their resources.
/// </remarks>
public sealed class EngineIgniter : IEngineStartup
{
    /// <summary>Starts a game with its supplied configuration or the default game configuration.</summary>
    public static void Ignite(IGame game, GameConfig? gameConfig = null)
        => new EngineIgniter().Start(game, gameConfig ?? new GameConfig());

    /// <summary>Composes and runs the supplied game until the platform requests shutdown.</summary>
    public void Start(IGame game, GameConfig gameConfig)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(gameConfig);

        if (game is IGameConfigurable configurable)
            configurable.Configure(gameConfig);

        ILogger logger = EngineLoggingFactory.CreateDevelopmentLogger();
        new EngineBootstrap(logger).Run(game, gameConfig);
    }
}
