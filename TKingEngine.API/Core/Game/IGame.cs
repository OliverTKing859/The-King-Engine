namespace TKingEngine.API.Core.Game
{
    /// <summary>
    ///     Public game contract driven by the engine runtime.
    /// </summary>
    public interface IGame
    {
        /// <summary>Initializes the game after the engine modules are active.</summary>
        void Initialize(IGameContext game);

        /// <summary>Runs one variable-step game update.</summary>
        void Update();

        /// <summary>Runs one fixed-step game update.</summary>
        void FixedUpdate();
    }
}
