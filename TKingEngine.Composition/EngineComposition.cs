using TKingEngine.API.Core.Game;

namespace TKingEngine.Composition;

/// <summary>
///     Public composition entry consumed by the Root startup boundary.
/// </summary>
/// <remarks>
///     Root delegates engine assembly to Composition exclusively through this entry.
///     The concrete <see cref="EngineCompositionBuilder"/> and all runtime implementations
///     remain internal; no <c>InternalsVisibleTo</c> is required.
/// </remarks>
public static class EngineComposition
{
    /// <summary>Composes the engine for one game and returns the runtime entry delegate.</summary>
    public static Action Compose(IGame game, GameConfig gameConfig)
        => new EngineCompositionBuilder().Build(game, gameConfig);
}