using TKingEngine.API.Core.Engine;
using TKingEngine.API.Core.Game;

namespace TKingEngine.Root;

/// <summary>Public engine entry that ignites and runs one game runtime.</summary>
/// <remarks>
/// The igniter implements the game-facing startup contract and delegates startup to
/// <see cref="EngineBootstrap"/>. It does not construct module implementations, create the
/// logger, or own runtime resources; logger creation and visibility belong to Composition.
/// </remarks>
public sealed class EngineIgniter : IEngineStartup
{
    /// <summary>Starts a game with its supplied configuration or the default game configuration.</summary>
    public static void Ignite(IGame game, GameConfig? gameConfig = null)
        => new EngineIgniter().Start(
            game,
            gameConfig ?? new GameConfig()
            );

    /// <summary>Composes and runs the supplied game until the platform requests shutdown.</summary>
    public void Start(IGame game, GameConfig gameConfig)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(gameConfig);

        if (game is IGameConfigurable configurable)
            configurable.Configure(gameConfig);

        new EngineBootstrap().Run(game, gameConfig);
    }
}
