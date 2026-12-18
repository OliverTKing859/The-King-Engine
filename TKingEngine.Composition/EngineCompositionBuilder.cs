using TKingEngine.API.Core.Event;
using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Core.Context;
using TKingEngine.Core.Game;
using TKingEngine.Core.Events;
using TKingEngine.Core.Game.Adapter;
using TKingEngine.Core.Loop;
using TKingEngine.Core.Loop.Registry;
using TKingEngine.Core.Orchestrator;
using TKingEngine.Core.Threading;
using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Graphics.Primitives;

using TKingEngine.Composition.Runtime;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Core.Game.Context;

using TKingEngine.Internal.Core.Time;

using TKingEngine.Composition.Registration;
using TKingEngine.Modules.Configuration;



namespace TKingEngine.Composition
{
    /// <summary>
    ///     🚀 <b>Root composition entry point</b> coordinating composition and runtime creation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The bootstrap class serves as the initial coordination routine that executes at startup.
    ///         It requests the selected composition, prepares its lifecycle, and delegates
    ///         runtime construction to the composition runtime builder.
    ///     </para>
    ///
    ///     <para>
    ///         <b>Core Responsibilities:</b>
    ///         <list type="bullet">
    ///             <item>
    ///                 <description>🏗️ <i>Instantiates and registers engine modules in the orchestrator.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🔌 <i>Wires inter-module backend services and contexts.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🩷 <i>Coordinates sequential pre-runtime lifecycle phases (Build, Config, Wire, Validate).</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🪟 <i>Binds window lifecycle callbacks to operational loops and disposal events.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description>🎮 <i>Powers application-specific initialization on load.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         <b>Non-Responsibilities:</b>
    ///         <list type="bullet">
    ///             <item>
    ///                 <description><i>Defining specific module behaviors or direct component loops.</i></description>
    ///             </item>
    ///             <item>
    ///                 <description><i>Managing active frame ticking or performance measurement during runtime.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IGame"/>
    ///         <seealso cref="EngineOrchestrator"/>
    ///         <seealso cref="EngineContext"/>
    ///         <seealso cref="EngineLoop"/>
    ///     </para>
    /// </remarks>
    internal sealed class EngineCompositionBuilder
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger for bootstrap diagnostics and lifecycle tracing.</i></summary>
        private readonly ILogger     _logger;
        /// <summary>🎆 <i>Engine event bus for inter-system decoupling.</i></summary>
        private readonly IEventBus   _eventBus;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="EngineCompositionBuilder"/> class.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This sets up the basic event distribution systems and timeline managers
        ///         before the full infrastructure modules are registered.
        ///     </para>
        /// </remarks>
        /// <param name="logger">🖨️ <i>Engine-wide logging provider for bootstrap tracking.</i></param>
        public EngineCompositionBuilder(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this._logger = logger;

            _eventBus    = new EventBus();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BUILD PIPELINE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🏗️ Builds and wires a fully initialized engine instance from the defined game logic.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This routing function constructs the entire service ecosystem by registering module singletons,
        ///         running prerequisite build/config routines, registering system backends, and attaching loaded/closed
        ///         listeners to the window lifetime loop.
        ///     </para>
        ///     <para>
        ///         After engine modules are activated, the game entry point receives its resolved
        ///         <see cref="IGame"/> through <see cref="IGame.Initialize"/>.
        ///         The public game update methods are adapted to the internal tick
        ///         lifecycle without exposing those lifecycle contracts to the game.
        ///     </para>
        ///     <para>
        ///         ⛔ Main-Thread <b>ONLY</b>.
        ///     </para>
        /// </remarks>
        /// <param name="game">🎮 <i>Game specification supplying custom runtime initialization.</i></param>
        /// <returns>A delegate that enters the configured platform runtime.</returns>
        internal Action Build(IGame game, GameConfig gameConfig)
        {
            ArgumentNullException.ThrowIfNull(game);
            ArgumentNullException.ThrowIfNull(gameConfig);

            var threading = new EngineThreadingContext();
            var workerPool = new WorkerPool(
                threading,
                _logger,
                WorkerPool.DefaultWorkerCount);
            var diagnosticsSink = new EngineDiagnosticsSink();
            var gameThreadServices = new EngineGameThreadServices();
            EngineOrchestrator orchestrator = EngineOrchestrator.Create(_logger);

            try
            {
            // Bootstrap: resolve configuration roots, load and merge boot files, then
            // resolve backend selections before any module is instantiated.
            ConfigurationRoots configRoots = ConfigurationRootResolver.ResolveDefault(_logger);
            IGameConfiguration bootstrapConfig =
                ConfigurationBootstrapLoader.Load(configRoots, _logger);
            ConfigurationProviderSelection resolvedBootstrap =
                ConfigurationProviderResolver.Resolve(bootstrapConfig, _logger);

            EngineModules modules = new ModuleRegistration(
                _logger,
                configRoots,
                resolvedBootstrap,
                gameConfig).Register(orchestrator);

            new ServiceRegistration().Register(
                orchestrator.ServiceRegistry,
                _eventBus,
                threading,
                workerPool,
                diagnosticsSink,
                gameThreadServices);

            orchestrator.RunBuildPhase();
            orchestrator.RunConfigurePhase();
            orchestrator.RunWirePhase();

            orchestrator.RunValidatePhase();

            IEngineTime engineTime = modules.Time.EngineTime;

            var engineContext = new EngineContext(
                _eventBus,
                engineTime,
                engineTime,
                engineTime
            );

            var windowAdapter = new EngineLoopWindowAdapter(modules.Window.Device);
            windowAdapter.SetPlatformCommandPump(modules.Window.ProcessPlatformCommands);
            windowAdapter.SetCloseRequest(() =>
                modules.Window.RequestPlatformClose(modules.Window.WindowId));
            var loop = new EngineLoop(
                engineContext,
                modules.Time.TimeUpdater,
                windowAdapter,
                modules.Window.WindowId,
                threading,
                workerPool,
                _logger,
                diagnosticsSink
            );
            gameThreadServices.Bind(
                loop.PostGameAction,
                loop.PostWindowConfiguration,
                loop.PostPlatformInputEvent,
                loop.WakeGameThread);
            modules.Configuration.BindRuntime(threading, workerPool, loop.WakeGameThread);
            modules.Input.BindPlatformInputDispatcher(loop.PostPlatformInputEvent);
            modules.WindowConfiguration.BindGameThreadDispatcher(loop.PostWindowConfiguration);
            loop.ConfigureRenderRate(modules.Renderer.RenderRateHz);


            GameContext gameContext = new(
                new GameInstanceId(1),
                _logger,
                modules.Configuration.Configuration,
                new RuntimeSettingsAdapter(
                    change => modules.WindowConfiguration.ApplyRuntimeSettings(change),
                    () => modules.Configuration.PersistGameSettings(game)),
                modules.Time.Time,
                modules.Input.Input,
                modules.Cursor.Cursor,
                modules.Window.Window,
                modules.Camera.Camera,
                modules.Graphics.Graphics,
                modules.Assets.Assets,
                modules.Mesh.Mesh,
                modules.Texture.Texture,
                modules.Shader.Shader,
                modules.Material.Material,
                modules.Renderer.Renderer,
                modules.UI.UI);

            loop.ConfigureGameThread(
                () =>
                {
                    if (game is IGameSettingsConsumer settingsConsumer
                        && modules.Configuration.Configuration.TryGet<IGameConfiguration>(out IGameConfiguration? gameSettings))
                        settingsConsumer.ConfigureSettings(gameSettings!);
                    game.Initialize(gameContext);
                },
                modules.Input.ApplyPlatformInputEvent,
                change =>
                {
                    modules.WindowConfiguration.ApplyExternalConfigurationOnGameThread(change);
                },
                modules.Configuration.ApplyPendingGameChanges);
                loop.ConfigureRenderThread(
                    change =>
                    {
                    modules.Graphics.Resize(new GraphicsExtent2D(
                            (uint)Math.Max(0, change.Extent.X),
                            (uint)Math.Max(0, change.Extent.Y)));
                    },
                orchestrator.RunRenderDisposedPhase);
            windowAdapter.SetPlatformInputPoller(modules.Input.PollPlatformDevices);

            var gameAdapter = new GameLifecycleAdapter(game, gameContext);

            loop.Lifecycle.RegisterUpdate(gameAdapter);
            loop.Lifecycle.RegisterFixedUpdate(gameAdapter);

            new EngineRuntimeLifecycleBindings(_logger, orchestrator, loop, threading, modules, windowAdapter).Bind();
            return loop.Run;
            }
            catch (Exception buildFailure)
            {
                var cleanupFailures = new List<Exception>();
                try
                {
                    orchestrator.RollbackComposition();
                }
                catch (Exception exception)
                {
                    cleanupFailures.Add(exception);
                }

                try
                {
                    workerPool.Dispose();
                }
                catch (Exception exception)
                {
                    cleanupFailures.Add(exception);
                }

                try
                {
                    threading.Dispose();
                }
                catch (Exception exception)
                {
                    cleanupFailures.Add(exception);
                }

                if (cleanupFailures.Count == 0)
                    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(buildFailure).Throw();

                cleanupFailures.Insert(0, buildFailure);
                throw new AggregateException("Engine composition failed and rollback cleanup reported errors.", cleanupFailures);
            }
        }

    }
}
