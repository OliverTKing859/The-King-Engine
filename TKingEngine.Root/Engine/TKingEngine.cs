using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Core.Game;
using TKingEngine.API.Core.Engine;

using TKingEngine.Core.Loop;

using TKingEngine.Root.Engine.Config.Logging;
using TKingEngine.Composition.Game.Instance;
using TKingEngine.Composition.Game.Instance.Registry;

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
        private readonly ILogger logger;
        private readonly Action saveEngineSettings;
        private readonly Action saveGameSettings;
        private readonly GameInstanceRegistry gameInstances = new();
        private long nextGameInstanceId;

        /// <summary>Game runtimes currently owned by this engine.</summary>
        public IReadOnlyCollection<GameInstance> GameInstances => gameInstances.Instances;
        public EngineState State { get; private set; } = EngineState.Ready;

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
            GameConfig gameConfig,
            Action closeRuntime,
            GameInstanceId initialId,
            Action saveEngineSettings,
            Action saveGameSettings)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.saveEngineSettings = saveEngineSettings
                ?? throw new ArgumentNullException(nameof(saveEngineSettings));
            this.saveGameSettings = saveGameSettings
                ?? throw new ArgumentNullException(nameof(saveGameSettings));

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
            State = EngineState.Running;
            var instance = gameInstances.Instances.FirstOrDefault()
                ?? throw new InvalidOperationException("The engine has no game instances to run.");

            instance.Run();
        }

        /// <summary>Runs one explicitly selected game runtime.</summary>
        public void Run(GameInstanceId id)
        {
            if (!gameInstances.TryGet(id, out var instance))
                throw new KeyNotFoundException($"GameInstance '{id}' is not registered.");

            (instance ?? throw new KeyNotFoundException($"GameInstance '{id}' is not registered.")).Run();
        }

        /// <summary>Creates another game runtime in this engine process.</summary>
        public GameInstance CreateGameInstance(IGame game)
            => CreateGameInstance(game, new GameConfig());

        /// <summary>Creates a game runtime with configuration local to that instance.</summary>
        public GameInstance CreateGameInstance(IGame game, GameConfig gameConfig)
        {
            ArgumentNullException.ThrowIfNull(game);
            ArgumentNullException.ThrowIfNull(gameConfig);

            // Each instance currently receives its own module graph. The shared logger and
            // configuration remain engine-owned until dynamic composition is introduced.
            var id = new GameInstanceId(++nextGameInstanceId);
            var runtime = new EngineBootstrap(logger).Build(game, id, gameConfig);
            var instance = runtime.TakeGameInstance(id);

            gameInstances.Add(instance);
            return instance;
        }

        /// <summary>Closes all game runtimes owned by this engine.</summary>
        public void Shutdown()
        {
            if (State is EngineState.ShuttingDown or EngineState.Disposed)
                return;

            State = EngineState.ShuttingDown;
            gameInstances.Dispose();
            State = EngineState.Disposed;
        }

        /// <summary>Requests shutdown of the current legacy runtime only.</summary>
        public void Close() => Shutdown();

        /// <summary>Explicitly persists the current engine settings.</summary>
        public void SaveEngineSettings() => saveEngineSettings();

        /// <summary>Explicitly persists the current game settings.</summary>
        public void SaveGameSettings() => saveGameSettings();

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

            nextGameInstanceId = Math.Max(nextGameInstanceId, id.Value);
            gameInstances.Add(instance);
        }

        internal GameInstance TakeGameInstance(GameInstanceId id)
            => gameInstances.Take(id);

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
        public static void Start(IGame game)
            => Start(game, new GameConfig());

        /// <summary>Bootstraps and runs a game with instance-local configuration.</summary>
        public static void Start(IGame game, GameConfig gameConfig)
        {
            ILogger logger = ConfigEngineLogging.CreateDevelopmentLogger();

            var engine = new EngineBootstrap(logger).Build(
                game,
                new GameInstanceId(1),
                gameConfig ?? throw new ArgumentNullException(nameof(gameConfig))
            );

            // ═══ Future
            // ═══ optional hooks
            // ═══ engine.DebugMode

            engine.Run();
        }
    } 
}
