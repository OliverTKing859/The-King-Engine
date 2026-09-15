using TKingEngine.API.Core.Game;

namespace TKingEngine.Root.Engine.Game
{
    /// <summary>Public handle for one independently owned game runtime.</summary>
    public sealed class GameInstance : IDisposable
    {
        private readonly Action run;
        private readonly Action close;
        private bool isClosed;

        public GameInstanceId Id { get; }
        public IGame Game { get; }
        public GameConfig Config { get; }
        public bool IsClosed => isClosed;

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
        }

        public void Run()
        {
            ObjectDisposedException.ThrowIf(isClosed, this);
            run();
        }

        public void Close()
        {
            if (isClosed)
                return;

            isClosed = true;
            close();
        }

        public void Dispose() => Close();
    }
}
