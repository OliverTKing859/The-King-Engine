using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Core.Game;
using TKingEngine.API.Core.Engine;
using TKingEngine.Core.Loop;

using TKingEngine.Root.Engine.Config.Logging;
using TKingEngine.Core.Game.Instance;

namespace TKingEngine.Root.Engine
{
    /// <summary>
    ///     🧱 <b>Outermost shell and runtime entry point</b> of the engine.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This wrapper owns the centralized <see cref="EngineLoop"/> and exposes the primary public 
    ///         control points required to initialize and run the host application.
    ///     </para>
    ///
    ///     <para>
    ///         The class is built exclusively through the bootstrapping framework. Direct construction 
    ///         outside the bootstrapper layout is restricted to maintain a clean composition boundary.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ <b>Layer Dependency:</b> The root assembly references core logic layers but must 
    ///         never hold direct reference dependencies to specific infrastructure implementations.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="EngineBootstrap"/>
    ///         <seealso cref="EngineLoop"/>
    ///     </para>
    /// </remarks>
    public sealed class TKingEngine
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ILogger _logger;
        private readonly EngineLoop _loop;
        private readonly Dictionary<GameInstanceId, GameInstance> _gameInstances = new();
        private long _nextGameInstanceId;

        /// <summary>Game runtimes currently owned by this engine.</summary>
        public IReadOnlyCollection<GameInstance> GameInstances => _gameInstances.Values;
        private int _state = (int)EngineState.Ready;

        public EngineState State
            => (EngineState)Volatile.Read(ref _state);

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="TKingEngine"/> class.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This receives the active pipeline loop already constructed and wired by 
        ///         the bootstrap loader.
        ///     </para>
        /// </remarks>
        /// <param name="loop">🔄 <i>The pre-wired update execution engine loop.</i></param>
        internal TKingEngine(
            EngineLoop loop,
            ILogger logger,
            IGame game,
            Action closeRuntime,
            GameInstanceId initialId,
            GameConfig gameConfig
            )
        {
            ArgumentNullException.ThrowIfNull(loop);
            this._logger = logger ?? throw new ArgumentNullException(nameof(logger));
            ArgumentNullException.ThrowIfNull(game);
            ArgumentNullException.ThrowIfNull(closeRuntime);
            ArgumentNullException.ThrowIfNull(gameConfig);

            this._loop = loop;
            AddGameInstance(initialId, game, gameConfig, loop, closeRuntime);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Starts the native window interface and blocks until a close state is reached.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This method delegates execution directly to the underlying runtime loop. It hooks 
        ///         the window pipeline and keeps control of the thread until module shutdown.
        ///     </para>
        /// </remarks>
        public void Run()
        {
            Interlocked.CompareExchange(
                ref _state,
                (int)EngineState.Running,
                (int)EngineState.Ready);

            var instance = _gameInstances.Values.FirstOrDefault()
                ?? throw new InvalidOperationException("The engine has no game instances to run.");

            _logger.Info(LogCategory.Core, nameof(TKingEngine), "[SHUTDOWN TRACE] TKingEngine.Run entering runtime");
            instance.Run();
            _logger.Info(LogCategory.Core, nameof(TKingEngine), "[SHUTDOWN TRACE] TKingEngine.Run returning from runtime");
        }

        /// <summary>Runs one explicitly selected game runtime.</summary>
        public void Run(GameInstanceId id)
        {
            if (!_gameInstances.TryGetValue(id, out var instance))
                throw new KeyNotFoundException($"GameInstance '{id}' is not registered.");

            Interlocked.CompareExchange(
                ref _state,
                (int)EngineState.Running,
                (int)EngineState.Ready);

            (instance ?? throw new KeyNotFoundException($"GameInstance '{id}' is not registered.")).Run();
        }

        /// <summary>Creates another game runtime in this engine process.</summary>
        /// <summary>Creates a game runtime with configuration local to that instance.</summary>
        public GameInstance CreateGameInstance(IGame game, GameConfig? gameConfig = null)
        {
            ArgumentNullException.ThrowIfNull(game);

            // Each instance currently receives its own module graph. The shared logger and
            // configuration remain engine-owned until dynamic composition is introduced.
            var id = new GameInstanceId(++_nextGameInstanceId);
            var runtime = new EngineBootstrap(_logger).Build(
                game,
                id,
                gameConfig ?? new GameConfig());
            var instance = runtime.TakeGameInstance(id);

            _gameInstances.Add(instance.Id, instance);
            return instance;
        }

        /// <summary>Closes all game runtimes owned by this engine.</summary>
        public void Shutdown()
        {
            while (true)
            {
                EngineState current = State;
                if (current is EngineState.ShuttingDown or EngineState.Disposed)
                    return;

                if (Interlocked.CompareExchange(
                        ref _state,
                        (int)EngineState.ShuttingDown,
                        (int)current)
                    == (int)current)
                {
                    _loop.Close();
                    return;
                }
            }
        }

        /// <summary>Requests shutdown of the current legacy runtime only.</summary>
        public void Close() => Shutdown();

        /// <summary>Explicitly persists the current engine settings.</summary>
        public void SaveEngineSettings()
        {
            // Configuration persistence is outside the Phase 0 baseline.
        }

        /// <summary>Explicitly persists the current game settings.</summary>
        public void SaveGameSettings()
        {
            // Configuration persistence is outside the Phase 0 baseline.
        }

        internal void MarkDisposedAfterRuntimeShutdown()
        {
            foreach (GameInstance instance in _gameInstances.Values)
                instance.MarkDisposedAfterRuntimeShutdown();

            Volatile.Write(ref _state, (int)EngineState.Disposed);
        }

        internal void MarkShutdownRequested()
        {
            while (true)
            {
                EngineState current = State;
                if (current is EngineState.ShuttingDown or EngineState.Disposed)
                    return;

                if (Interlocked.CompareExchange(
                        ref _state,
                        (int)EngineState.ShuttingDown,
                        (int)current)
                    == (int)current)
                    return;
            }
        }

        private void AddGameInstance(
            GameInstanceId id,
            IGame game,
            GameConfig gameConfig,
            EngineLoop runtimeLoop,
            Action closeRuntime)
        {
            var instance = new GameInstance(
                id,
                game,
                gameConfig,
                runtimeLoop.Run,
                closeRuntime
            );

            _nextGameInstanceId = Math.Max(_nextGameInstanceId, id.Value);
            _gameInstances.Add(id, instance);
        }

        internal GameInstance TakeGameInstance(GameInstanceId id)
            => _gameInstances.Remove(id, out GameInstance? instance)
                ? instance
                : throw new KeyNotFoundException($"GameInstance '{id}' is not registered.");

        /// <summary>
        ///     🚀 Bootstraps a fully wired engine instance and immediately initiates runtime execution.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This represents a convenience helper route for host backends. It instantiates default 
        ///         diagnostic logging systems, executes the bootstrap process, and triggers the main-thread update loop.
        ///     </para>
        /// </remarks>
        /// <param name="game">🎮 <i>The user game application instance to configure and run.</i></param>
        /// <summary>Bootstraps and runs a game with instance-local configuration.</summary>
        public static void Start(IGame game, GameConfig? gameConfig = null)
        {
            ILogger logger = ConfigEngineLogging.CreateDevelopmentLogger();

            var engine = new EngineBootstrap(logger).Build(
                game,
                new GameInstanceId(1),
                gameConfig ?? new GameConfig());

            // ═══ Future
            // ═══ optional hooks
            // ═══ engine.DebugMode

            engine.Run();
        }
    } 
}
