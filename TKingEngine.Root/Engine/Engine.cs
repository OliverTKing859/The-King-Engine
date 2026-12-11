using TKingEngine.API.Core.Game;
using TKingEngine.Root.Engine;

namespace TKingEngine.API.Core.Engine
{
    /// <summary>
    ///     🚀 <b>Public game entry point</b> that activates the engine runtime.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The type is declared in the API namespace so a game names only public contracts,
    ///         while the implementation stays in the composition root. The API assembly carries
    ///         no behaviour; this assembly does.
    ///     </para>
    ///     <para>
    ///         Startup delegates to <see cref="EngineStartup"/>, which fulfils
    ///         <see cref="IEngineStartup"/>. Configuration folders are resolved by the engine, so
    ///         a game supplies no paths and no <see cref="GameConfig"/> is required.
    ///     </para>
    /// </remarks>
    public static class Engine
    {
        /// <summary>
        ///     🔄 Composes the engine for a game and blocks until the runtime closes.
        /// </summary>
        /// <param name="game">🎮 <i>The user game application instance to configure and run.</i></param>
        /// <param name="gameConfig">📦 <i>Optional instance-local game configuration.</i></param>
        public static void Start(IGame game, GameConfig? gameConfig = null)
        {
            ArgumentNullException.ThrowIfNull(game);

            new EngineStartup().Start(game, gameConfig ?? new GameConfig());
        }
    }
}
