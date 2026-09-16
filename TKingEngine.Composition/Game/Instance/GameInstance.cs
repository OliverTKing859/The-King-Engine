using TKingEngine.API.Core.Game;

namespace TKingEngine.Composition.Game.Instance
{
    /// <summary>Public handle for one independently owned game runtime.</summary>
    public sealed class GameInstance : IDisposable
    {
        private readonly Action run;
        private readonly Action close;
        public GameInstanceId Id { get; }
        public IGame Game { get; }
        public GameConfig Config { get; }
        public GameInstanceState State { get; private set; } = GameInstanceState.Created;
        public bool IsClosed => State is GameInstanceState.Closing or GameInstanceState.Disposed;

        internal GameInstance(
            GameInstanceId id,
            IGame game,
            GameConfig config,
            Action run,
            Action close)
        {
            Game = game ?? throw new ArgumentNullException(nameof(game));
            Config = config ?? throw new ArgumentNullException(nameof(config));
            Id = id;
            this.run = run ?? throw new ArgumentNullException(nameof(run));
            this.close = close ?? throw new ArgumentNullException(nameof(close));
            State = GameInstanceState.Validated;
        }

        public void Run()
        {
            if (State is GameInstanceState.Disposed or GameInstanceState.Closing)
                throw new ObjectDisposedException(nameof(GameInstance));

            try
            {
                State = GameInstanceState.Running;
                run();
            }
            catch
            {
                State = GameInstanceState.Failed;
                throw;
            }
        }

        public void Close()
        {
            if (State is GameInstanceState.Closing or GameInstanceState.Disposed)
                return;

            State = GameInstanceState.Closing;

            try
            {
                close();
                State = GameInstanceState.Disposed;
            }
            catch
            {
                State = GameInstanceState.Failed;
                throw;
            }
        }

        public void Dispose() => Close();
    }
}
