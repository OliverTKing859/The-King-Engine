using TKingEngine.API.Core.Engine;
using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Root.Engine.Config.Logging;

namespace TKingEngine.Root.Engine
{
    /// <summary>
    ///     🚀 <b>Engine startup implementation</b> of the public API contract.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="global::TKingEngine.API.Core.Engine.IEngineStartup"/> is the game-facing
    ///         contract; this root-layer type is the one that fulfils it. The class only selects
    ///         the logging baseline and hands the game to the composition pipeline, so startup
    ///         behaviour stays in the composition root and never in the API layer.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="EngineBootstrap"/>
    ///         <seealso cref="TKingEngine"/>
    ///     </para>
    /// </remarks>
    public sealed class EngineStartup : IEngineStartup
    {
        /// <summary>
        ///     🏗️ Composes the engine for the given game and blocks until the runtime closes.
        /// </summary>
        /// <param name="game">🎮 <i>Game implementation driven by the engine runtime.</i></param>
        /// <param name="gameConfig">📦 <i>Configuration owned by this game instance.</i></param>
        public void Start(IGame game, GameConfig gameConfig)
        {
            ArgumentNullException.ThrowIfNull(game);
            ArgumentNullException.ThrowIfNull(gameConfig);

            ILogger logger = ConfigEngineLogging.CreateDevelopmentLogger();

            TKingEngine engine = new EngineBootstrap(logger).Build(
                game,
                new GameInstanceId(1),
                gameConfig);

            engine.Run();
        }
    }
}
