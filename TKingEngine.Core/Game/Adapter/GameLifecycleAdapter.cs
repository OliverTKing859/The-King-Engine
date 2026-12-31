using TKingEngine.API.Core.Game;

using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Core.Game.Adapter
{
    /// <summary>
    ///     Bridges the public game contract to the internal engine tick phases.
    /// </summary>
    internal sealed class GameLifecycleAdapter :
        ITickable,
        IFixedTickable,
        TKingEngine.Core.Runtime.Contracts.IGameLifecycleAdapterContract
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly IGame        _game;
        private readonly IGameContext _context;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public GameLifecycleAdapter(IGame game, IGameContext context)
        {
            ArgumentNullException.ThrowIfNull(game);
            ArgumentNullException.ThrowIfNull(context);

            this._game    = game;
            this._context = context;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // GAME LIFECYCLE ADAPTATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void Initialize()
            => _game.Initialize(_context);

        public void Tick(double deltaTime)
            => _game.Update();

        public void FixedTick(double fixedDeltaTime)
            => _game.FixedUpdate();
    }
}
