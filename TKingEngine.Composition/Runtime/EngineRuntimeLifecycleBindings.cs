using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Core.Threading;

using TKingEngine.Composition.Registration;
using TKingEngine.Composition.Runtime.Registry;

using TKingEngine.Core.Runtime;
using TKingEngine.Core.Runtime.Contracts;

namespace TKingEngine.Composition.Runtime;

/// <summary>Binds platform-load, runtime shutdown, and disposal callbacks for one composition.</summary>
/// <remarks>
/// This adapter owns callback sequencing and error aggregation only. Module resources remain
/// owned by their modules; the Core orchestrator dispatches their lifecycle phases.
/// </remarks>
internal sealed class EngineRuntimeLifecycleBindings
{
    private readonly ILogger                     _logger;
    private readonly IEngineOrchestratorContract _orchestrator;
    private readonly IEngineLoopContract         _loop;
    private readonly IEngineThreadingContext     _threading;
    private readonly EngineModules               _modules;
    private readonly IEngineLoopWindowContract   _window;

    public EngineRuntimeLifecycleBindings(
        ILogger                     logger,
        IEngineOrchestratorContract orchestrator,
        IEngineLoopContract         loop,
        IEngineThreadingContext     threading,
        EngineModules               modules,
        IEngineLoopWindowContract   window
        )
    {
        _logger       = logger       ?? throw new ArgumentNullException(nameof(logger));
        _orchestrator = orchestrator ?? throw new ArgumentNullException(nameof(orchestrator));
        _loop         = loop         ?? throw new ArgumentNullException(nameof(loop));
        _threading    = threading    ?? throw new ArgumentNullException(nameof(threading));
        _modules      = modules      ?? throw new ArgumentNullException(nameof(modules));
        _window       = window       ?? throw new ArgumentNullException(nameof(window));
    }

    /// <summary>Installs callbacks used by the platform loop to enter and leave runtime phases.</summary>
    public void Bind()
    {
        int shutdownStarted = 0;
        Exception? deferredShutdownFailure = null;

        Action closeRuntime = () =>
        {
            if (Interlocked.Exchange(ref shutdownStarted, 1) != 0)
            {
                _logger.Debug(LogCategory.Core, nameof(EngineRuntimeLifecycleBindings),
                    "Shutdown request ignored because shutdown is already executing or complete."
                );

                return;
            }

            _threading.RequireRoleOwnerThread(ThreadRole.Platform);
            using (_threading.EnterRole(ThreadRole.Platform))
            {
                _modules.Window.StopAcceptingPlatformCommands();
                _threading.BeginShutdown();
            }
        };

        Action completeRuntimeShutdown = () =>
        {
            _threading.RequireRoleOwnerThread(ThreadRole.Platform);
            var failures = new List<Exception>();
            bool runtimeStopFailed = false;

            using (_threading.EnterRole(ThreadRole.Platform))
            {
                Capture("Module shutdown", _orchestrator.RunShutdownPhase);
                Stop("Game", _loop.StopGameThread);
                Stop("Render", _loop.StopRenderThread);
                Stop("Worker", _loop.StopWorkerPool);

                try
                {
                    _threading.CompleteShutdown();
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
                        _threading.AcknowledgeRuntimeStopped();
                        _orchestrator.AcknowledgeRuntimeShutdownComplete();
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
                : new AggregateException(
                    "Runtime shutdown failed.",
                    failures
                    );

            // A stop failure means the runtime completion boundary was not proven.
            // Throwing prevents module disposal from crossing that boundary.
            if (runtimeStopFailed)
                throw deferredShutdownFailure;

            void Stop(string runtimeName, Action stop)
            {
                try
                {
                    _logger.Info(LogCategory.Core, nameof(EngineRuntimeLifecycleBindings),
                        $"Stopping {runtimeName} runtime."
                    );
                    stop();
                }

                catch (Exception exception)
                {
                    failures.Add(exception);
                    runtimeStopFailed = true;
                }
            }

            void Capture(string operation, Action action)
            {
                try
                {
                    _logger.Info(LogCategory.Core, nameof(EngineRuntimeLifecycleBindings),
                        $"Starting {operation}."
                    );
                    action();
                }

                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
        };

        _loop.BindRuntimeShutdown(closeRuntime);
        _loop.BindRuntimeCompletion(completeRuntimeShutdown);

        Action? loaded = null;
        loaded = () =>
        {
            _window.Loaded -= loaded;
            _logger.Info(LogCategory.Core, nameof(EngineRuntimeLifecycleBindings),
                $"Platform load entered | Thread={Thread.CurrentThread.Name ?? "<unnamed>"} "
                + $"| Id={Environment.CurrentManagedThreadId} | Role={_threading.CurrentRole}"
            );

            using (_threading.EnterRole(ThreadRole.Platform))
            {
                _loop.StartWorkerPool();
                _orchestrator.RunActivatePhase();
                _orchestrator.RunRuntimePhase(
                    new RuntimeRegistry(EngineRuntimeFactory.Instance.CreateLoopRegistry(_loop.Lifecycle))
                    );
                _loop.StartRenderThread();
                _loop.StartGameThread();
            }
        };

        _window.Loaded += loaded;
        _loop.BindRuntimeDisposal(() =>
        {
            var failures = new List<Exception>();
            CaptureDisposal("Modules", _orchestrator.RunDisposedPhase);
            CaptureDisposal("Runtime systems", _loop.DisposeLifecycleSystems);

            if (deferredShutdownFailure is not null)
                failures.Add(deferredShutdownFailure);

            if (failures.Count == 1)
                throw failures[0];

            if (failures.Count > 1)
                throw new AggregateException(
                    "Engine disposal failed.",
                    failures
                    );

            void CaptureDisposal(string operation, Action dispose)
            {
                try
                {
                    _logger.Info(LogCategory.Core, nameof(EngineRuntimeLifecycleBindings),
                        $"Disposing {operation}."
                    );
                    dispose();
                }

                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
        }
        );
    }
}
