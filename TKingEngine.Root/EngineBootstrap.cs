using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Composition;

namespace TKingEngine.Root;

/// <summary>Hands a game and its configuration to Composition and enters the resulting runtime.</summary>
/// <remarks>
/// This is the Root startup boundary only. Module creation, service registration, lifecycle
/// orchestration, and runtime wiring belong to Composition and Core.
/// </remarks>
internal sealed class EngineBootstrap(ILogger logger)
{
    private readonly ILogger _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <summary>Builds the engine composition and runs it synchronously until shutdown.</summary>
    public void Run(IGame game, GameConfig gameConfig)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(gameConfig);

        Action run = new EngineCompositionBuilder(_logger).Build(game, gameConfig);
        run();
    }
}
