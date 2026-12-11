using TKingEngine.API.Core.Game;

namespace TKingEngine.API.Core.Engine
{
    /// <summary>
    /// Startup contract implemented by the engine runtime that activates a game.
    /// </summary>
    /// <remarks>
    /// The contract describes what a runtime must do with a game; it carries no behaviour.
    /// Composition layers implement it, and the game receives its services through
    /// <see cref="IGameContext"/> once the runtime is active.
    /// </remarks>
    public interface IEngineStartup
    {
        /// <summary>
        /// Composes the engine for <paramref name="game"/> and blocks until the runtime closes.
        /// </summary>
        /// <param name="game">Game implementation driven by the engine runtime.</param>
        /// <param name="gameConfig">Configuration owned by this game instance.</param>
        void Start(IGame game, GameConfig gameConfig);
    }
}
