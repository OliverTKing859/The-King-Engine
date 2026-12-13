using TKingEngine.API.Core.Event;
using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Core.Context;
using TKingEngine.Core.Events;
using TKingEngine.Core.Game.Adapter;
using TKingEngine.Core.Loop;
using TKingEngine.Core.Loop.Registry;
using TKingEngine.Core.Orchestrator;
using TKingEngine.Core.Threading;
using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Graphics.Primitives;

using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Game.Context;

using TKingEngine.Internal.Core.Time;

using TKingEngine.Root.Engine.Composition.Module;
using TKingEngine.Root.Engine.Composition.Services;
using TKingEngine.Root.Engine.Bootstrap;
using TKingEngine.Root.Engine.Configuration;

using EngineWindowDevice = TKingEngine.Internal.Window.Device.IWindowDevice;

using Vec2I = TKingEngine.Mathematics.Albredo.Vector2.Vec2I<int>;

namespace TKingEngine.Root.Engine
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
    internal sealed class EngineBootstrap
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
        ///     🐣 Initializes a new instance of the <see cref="EngineBootstrap"/> class.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This sets up the basic event distribution systems and timeline managers
        ///         before the full infrastructure modules are registered.
        ///     </para>
        /// </remarks>
        /// <param name="logger">🖨️ <i>Engine-wide logging provider for bootstrap tracking.</i></param>
        public EngineBootstrap(ILogger logger)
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
        /// <returns>🧱 <i>A configured, runnable engine wrapper instance.</i></returns>
        public TKingEngine Build(IGame game)
            => Build(game, new GameInstanceId(1), new GameConfig());

        internal TKingEngine Build(
            IGame          game,
            GameInstanceId gameInstanceId,
            GameConfig     gameConfig
            )
        {
            ArgumentNullException.ThrowIfNull(game);
            ArgumentNullException.ThrowIfNull(gameConfig);

            var threading = new EngineThreadingContext();
            var workerPool = new WorkerPool(
                threading,
                _logger,
                WorkerPool.DefaultWorkerCount);
            EngineOrchestrator orchestrator = EngineOrchestrator.Create(_logger);

            // Bootstrap: resolve configuration roots, load and merge boot files, then
            // resolve backend selections before any module is instantiated.
            ConfigurationRoots configRoots = ConfigurationRootResolver.ResolveDefault(_logger);
            IGameConfiguration bootstrapConfig =
                new BootstrapConfigService(configRoots, _logger).Load();
            ResolvedBootstrapConfig resolvedBootstrap =
                new BootstrapConfigResolver(_logger).Resolve(bootstrapConfig);

            EngineModules modules = new ModuleRegistration(_logger, configRoots, resolvedBootstrap).Register(orchestrator);

            new ServiceRegistration().Register(orchestrator.ServiceRegistry, _eventBus, threading);

            orchestrator.RunBuildPhase();
            orchestrator.RunConfigPhase();
            orchestrator.RunWirePhase();

            modules.Configuration.ConfigurationApplying += modules.WindowConfiguration.ApplyExternalConfiguration;

            orchestrator.RunValidatePhase();

            IEngineTime engineTime = modules.Time.Manager;

            var engineContext = new EngineContext(
                _eventBus,
                engineTime,
                engineTime,
                engineTime
            );

            var windowAdapter = new WindowLoopAdapter(modules.Window.Registry.Get(modules.Window.WindowId).Device);
            windowAdapter.SetPlatformCommandPump(modules.Window.ProcessPlatformCommands);
            windowAdapter.SetCloseRequest(() =>
                modules.Window.RequestPlatformClose(modules.Window.WindowId));
            var diagnosticsSink = new EngineDiagnosticsSink();
            modules.Renderer.Manager.AttachDiagnosticsSink(diagnosticsSink);
            modules.UI.Manager.BindDiagnosticsSink(diagnosticsSink);
            modules.Renderer.Manager.AttachOverlayFrameSource(modules.UI.Manager);
            var loop = new EngineLoop(
                engineContext,
                modules.Time.Manager,
                windowAdapter,
                modules.Window.WindowId,
                threading,
                workerPool,
                _logger,
                diagnosticsSink
            );
            modules.Shader.AttachWorkerRuntime(workerPool, loop.PostGameAction);
            loop.ConfigureRenderRate(modules.Renderer.Settings.Hz);


            GameContext gameContext = new(
                gameInstanceId,
                _logger,
                modules.Configuration.Configuration,
                new BaselineRuntimeSettings(change =>
                    modules.WindowConfiguration.ApplyRuntimeSettings(change)),
                modules.Time.Time,
                modules.Input.Input,
                modules.Cursor.Cursor,
                modules.Window.Registry.Get(modules.Window.WindowId).Facade,
                modules.Camera.Camera,
                modules.Graphics.Graphics,
                modules.Assets.Assets,
                modules.Mesh.Facade,
                modules.Texture.Facade,
                modules.Shader.Shader,
                modules.Material.Facade,
                modules.Renderer.Renderer,
                modules.UI.UI);

            loop.ConfigureGameThread(
                () => game.Initialize(gameContext),
                modules.Input.Manager.ApplyPlatformInputEvent,
                change =>
                {
                    modules.WindowConfiguration.ApplyExternalConfigurationOnGameThread(change);
                },
                modules.Configuration.ApplyPendingGameChanges);
                loop.ConfigureRenderThread(
                    change =>
                    {
                        modules.Graphics.Manager.Resize(new GraphicsExtent2D(
                            (uint)Math.Max(0, change.Extent.X),
                            (uint)Math.Max(0, change.Extent.Y)));
                    },
                () =>
                {
                    // Each cleanup step runs independently so that a failure in one
                    // step does not prevent later steps from executing.
                    var renderDisposeFailures = new List<Exception>();

                    void TryDisposeRenderStep(string label, Action action)
                    {
                        try
                        {
                            action();
                        }
                        catch (Exception ex)
                        {
                            _logger.Error(LogCategory.Core, nameof(EngineBootstrap),
                                $"Render disposal step failed: {label}", ex);
                            renderDisposeFailures.Add(ex);
                        }
                    }

                    // Ordering is significant: renderer releases its GPU resources first,
                    // then the UI ImGui context is destroyed, then graphics bindings and
                    // the device are torn down.
                    TryDisposeRenderStep("RendererManager",         () => modules.Renderer.Manager.Dispose());
                    TryDisposeRenderStep("UIRenderResources",        () => modules.UI.DisposeRenderResources());
                    TryDisposeRenderStep("GraphicsResourceBindings", () => modules.Graphics.Manager.ReleaseResourceBindings());
                    TryDisposeRenderStep("TextureManager",           () => modules.Texture.Manager.Dispose());
                    TryDisposeRenderStep("MeshManager",              () => modules.Mesh.Manager.Dispose());
                    TryDisposeRenderStep("GraphicsManager",          () => modules.Graphics.Manager.Dispose());

                    if (renderDisposeFailures.Count == 1)
                        throw renderDisposeFailures[0];
                    if (renderDisposeFailures.Count > 1)
                        throw new AggregateException("One or more render disposal steps failed.", renderDisposeFailures);
                });
            modules.Input.Manager.BindPlatformInputDispatcher(loop.PostPlatformInputEvent);
            modules.Configuration.ConfigurationService.BindThreadingContext(threading);
            modules.Configuration.ConfigurationService.BindWorkerPool(workerPool);
            modules.Configuration.ConfigurationService.BindGameThreadWake(loop.WakeGameThread);
            modules.WindowConfiguration.BindGameThreadDispatcher(loop.PostWindowConfiguration);
            windowAdapter.SetPlatformInputPoller(modules.Input.Manager.PollPlatformDevices);

            var gameAdapter = new GameLifecycleAdapter(game, gameContext);

            loop.Lifecycle.RegisterUpdate(gameAdapter);
            loop.Lifecycle.RegisterFixedUpdate(gameAdapter);

            TKingEngine? engineOwner = null;
            int shutdownStarted = 0;
            Exception? deferredShutdownFailure = null;
            Action closeRuntime = () =>
            {
                if (Interlocked.Exchange(ref shutdownStarted, 1) != 0)
                {
                    _logger.Debug(LogCategory.Core, nameof(EngineBootstrap),
                        "Shutdown request ignored because shutdown is already executing or complete.");
                    return;
                }

                engineOwner?.MarkShutdownRequested();
                threading.RequireRoleOwnerThread(ThreadRole.Platform);
                using (threading.EnterRole(ThreadRole.Platform))
                {
                    modules.Window.StopAcceptingPlatformCommands();
                    threading.BeginShutdown();
                }
            };

            Action completeRuntimeShutdown = () =>
            {
                threading.RequireRoleOwnerThread(ThreadRole.Platform);
                var failures = new List<Exception>();
                bool runtimeStopFailed = false;

                using (threading.EnterRole(ThreadRole.Platform))
                {
                    _logger.Info(LogCategory.Core, nameof(EngineBootstrap), "[SHUTDOWN TRACE] Module shutdown starting");
                    try
                    {
                        orchestrator.RunShutdownPhase();
                    }
                    catch (Exception exception)
                    {
                        failures.Add(exception);
                    }

                    try
                    {
                        _logger.Info(LogCategory.Core, nameof(EngineBootstrap), "[SHUTDOWN TRACE] Game stop starting");
                        loop.StopGameThread();
                        _logger.Info(LogCategory.Core, nameof(EngineBootstrap), "GAME THREAD STOPPED");
                    }
                    catch (Exception exception)
                    {
                        failures.Add(exception);
                        runtimeStopFailed = true;
                    }

                    try
                    {
                        _logger.Info(LogCategory.Core, nameof(EngineBootstrap), "[SHUTDOWN TRACE] Render stop starting");
                        loop.StopRenderThread();
                        _logger.Info(LogCategory.Core, nameof(EngineBootstrap), "RENDER THREAD STOPPED");
                    }
                    catch (Exception exception)
                    {
                        failures.Add(exception);
                        runtimeStopFailed = true;
                    }

                    try
                    {
                        _logger.Info(LogCategory.Core, nameof(EngineBootstrap), "[SHUTDOWN TRACE] Worker stop starting");
                        loop.StopWorkerPool();
                        _logger.Info(LogCategory.Core, nameof(EngineBootstrap), "WORKER POOL STOPPED");
                    }
                    catch (Exception exception)
                    {
                        failures.Add(exception);
                        runtimeStopFailed = true;
                    }

                    try
                    {
                        threading.CompleteShutdown();
                    }
                    catch (Exception exception)
                    {
                        failures.Add(exception);
                        runtimeStopFailed = true;
                    }

                    if (!runtimeStopFailed)
                    {
                        try
                        {
                            threading.AcknowledgeRuntimeStopped();
                            orchestrator.AcknowledgeRuntimeShutdownComplete();
                        }
                        catch (Exception exception)
                        {
                            failures.Add(exception);
                            runtimeStopFailed = true;
                        }
                    }
                }

                if (failures.Count == 0)
                    return;

                deferredShutdownFailure = failures.Count == 1
                    ? failures[0]
                    : new AggregateException("Runtime shutdown failed.", failures);

                // A stop failure means the runtime completion boundary was not proven.
                // Throwing prevents module disposal from crossing that boundary.
                if (runtimeStopFailed)
                    throw deferredShutdownFailure;
            };

            Action? loaded = null;

            loop.BindRuntimeShutdown(closeRuntime);
            loop.BindRuntimeCompletion(completeRuntimeShutdown);

            loaded = () =>
            {
                windowAdapter.Loaded -= loaded;

                _logger.Info(LogCategory.Core, nameof(EngineBootstrap),
                    $"Platform Loaded callback entered: EngineBootstrap.loaded | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");

                using (threading.EnterRole(ThreadRole.Platform))
                {
                    _logger.Info(LogCategory.Core, nameof(EngineBootstrap), "Startup step: WorkerPool.Start");
                    loop.StartWorkerPool();
                    _logger.Info(LogCategory.Core, nameof(EngineBootstrap), "Startup step: RunActivatePhase");
                    orchestrator.RunActivatePhase();
                    _logger.Info(LogCategory.Core, nameof(EngineBootstrap), "Startup step: RunRuntimePhase");
                    orchestrator.RunRuntimePhase(new RuntimeRegistry(new EngineLoopRegistry(loop.Lifecycle)));
                    _logger.Info(LogCategory.Core, nameof(EngineBootstrap), "Startup step: RenderThread.Start");
                    loop.StartRenderThread();
                    _logger.Info(LogCategory.Core, nameof(EngineBootstrap), "Startup step: GameThread.Start");
                    loop.StartGameThread();
                }

                _logger.Info(LogCategory.Core, nameof(EngineBootstrap),
                    $"Platform Loaded callback completed: EngineBootstrap.loaded | Name={Thread.CurrentThread.Name ?? "<unnamed>"} | Id={Environment.CurrentManagedThreadId} | Role={threading.CurrentRole}");
            };

            windowAdapter.Loaded         += loaded;
            _logger.Debug(LogCategory.Core, nameof(EngineBootstrap),
                "Loaded callback subscription: EngineBootstrap.loaded");

            loop.BindRuntimeDisposal(() =>
            {
                _logger.Info(LogCategory.Core, nameof(EngineBootstrap), "DISPOSE BEGIN");
                var failures = new List<Exception>();

                try
                {
                    _logger.Info(LogCategory.Core, nameof(EngineBootstrap), "[DISPOSE TRACE] Module dispose starting");
                    orchestrator.RunDisposePhase();
                    _logger.Info(LogCategory.Core, nameof(EngineBootstrap), "[DISPOSE TRACE] Module dispose completed");
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }

                try
                {
                    loop.DisposeLifecycleSystems();
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }

                if (failures.Count == 0)
                {
                    try
                    {
                        engineOwner?.MarkDisposedAfterRuntimeShutdown();
                        _logger.Info(LogCategory.Core, nameof(EngineBootstrap), "ENGINE DISPOSED");
                    }
                    catch (Exception exception)
                    {
                        failures.Add(exception);
                    }
                }

                if (deferredShutdownFailure is not null)
                    failures.Add(deferredShutdownFailure);

                if (failures.Count == 1)
                    throw failures[0];

                if (failures.Count > 1)
                    throw new AggregateException("Engine disposal failed.", failures);
            });

            TKingEngine engine = new(
                loop,
                _logger,
                game,
                closeRuntime,
                gameInstanceId,
                gameConfig);
            engineOwner = engine;
            return engine;
        }

        private sealed class WindowLoopAdapter : IEngineLoopWindow
        {
            private readonly EngineWindowDevice _device;
            private Action? _processPlatformCommands;
            private Action? _pollPlatformInput;
            private Func<bool>? _requestClose;

            public WindowLoopAdapter(EngineWindowDevice device)
            {
                this._device = device ?? throw new ArgumentNullException(nameof(device));
            }

            public event Action? Loaded
            {
                add    => _device.Loaded += value;
                remove => _device.Loaded -= value;
            }

            public event Action<double>? Updated
            {
                add    => _device.Updated += value;
                remove => _device.Updated -= value;
            }

            public event Action<double>? Rendered
            {
                add    => _device.Rendered += value;
                remove => _device.Rendered -= value;
            }

            public event Action? CloseRequested
            {
                add    => _device.CloseRequested += value;
                remove => _device.CloseRequested -= value;
            }

            public event Action<Vec2I>? Resized
            {
                add    => _device.Resized += value;
                remove => _device.Resized -= value;
            }

            public Vec2I ClientExtent
                => _device.ClientExtent;

            public bool IsMinimized => _device.IsMinimized;

            public void Close()     => _requestClose?.Invoke();

            public bool TryCenter() => _device.TryCenter();

            public void SetPlatformCommandPump(Action processPlatformCommands)
                => this._processPlatformCommands = processPlatformCommands
                    ?? throw new ArgumentNullException(nameof(processPlatformCommands));

            public void SetCloseRequest(Func<bool> requestClose)
                => this._requestClose = requestClose
                    ?? throw new ArgumentNullException(nameof(requestClose));

            public void SetPlatformInputPoller(Action pollPlatformInput)
                => this._pollPlatformInput = pollPlatformInput
                    ?? throw new ArgumentNullException(nameof(pollPlatformInput));

            public void ProcessPlatformCommands()
                => _processPlatformCommands?.Invoke();

            public void PollPlatformInput()
                => _pollPlatformInput?.Invoke();

            public void Run()       => _device.Run();
        }

        private sealed class BaselineRuntimeSettings : IRuntimeSettings
        {
            private readonly Func<WindowSettingsChange, RuntimeSettingsChangeResult> _updateWindow;

            public BaselineRuntimeSettings(
                Func<WindowSettingsChange, RuntimeSettingsChangeResult> updateWindow)
            {
                this._updateWindow = updateWindow;
            }

            public RuntimeSettingsChangeResult UpdateWindow(WindowSettingsChange change)
                => _updateWindow(change);

            public RuntimeSettingsChangeResult Persist()
                => new(RuntimeSettingsChangeStatus.Unhandled);
        }
    }
}
