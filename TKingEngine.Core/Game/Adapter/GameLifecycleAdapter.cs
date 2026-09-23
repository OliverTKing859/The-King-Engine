using TKingEngine.API.Core.Game;
using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Core.Game.Adapter
{
    /// <summary>
    ///     Bridges the public game contract to the internal engine tick phases.
    /// </summary>
    internal sealed class GameLifecycleAdapter : ITickable, IFixedTickable
    {
        private readonly IGame game;
        private readonly IGameContext context;

        public GameLifecycleAdapter(IGame game, IGameContext context)
        {
            ArgumentNullException.ThrowIfNull(game);
            ArgumentNullException.ThrowIfNull(context);

            this.game = game;
            this.context = context;
        }

        public void Initialize()
            => game.Initialize(context);

        public void Tick(double deltaTime)
            => game.Update();

        public void FixedTick(double fixedDeltaTime)
            => game.FixedUpdate();
    }
}
