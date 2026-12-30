using TKingEngine.API.Core.Event;
using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Module.Window;

using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Loop.Registry;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Core.Time;
using TKingEngine.Internal.Core.Time.Timing;
using TKingEngine.Internal.Input.Sink;
using TKingEngine.Internal.Window.Device;

using TKingEngine.Core.Loop;
using TKingEngine.Core.Module;
using TKingEngine.Core.Module.Registry;
using TKingEngine.Core.Services;

namespace TKingEngine.Core.Runtime.Contracts;

/// <summary>
///     Composition-facing control contract for the Core module orchestrator.
/// </summary>
/// <remarks>
///     Composition coordinates lifecycle phases exclusively through this contract; the
///     concrete <c>EngineOrchestrator</c> implementation remains internal to Core.
/// </remarks>
public interface IEngineOrchestratorContract
{
    IModuleRegistry ModuleRegistry { get; }
    IServiceRegistry ServiceRegistry { get; }
    void RunBuildPhase();
    void RunConfigurePhase();
    void RunWirePhase();
    void RunValidatePhase();
    void RunActivatePhase();
    void RunRuntimePhase(IRuntimeRegistry registry);
    void RunShutdownPhase();
    void RunDisposedPhase();
    void RunRenderDisposedPhase();
    void RollbackComposition();
    void AcknowledgeRuntimeShutdownComplete();
}

/// <summary>Lifecycle registration surface consumed by Composition for the game adapter.</summary>
public interface IEngineLoopLifecycleContract
{
    void RegisterUpdate(ITickable system);
    void RegisterFixedUpdate(IFixedTickable system);
}

/// <summary>Composition-facing window callback binding surface for the engine loop window.</summary>
public interface IEngineLoopWindowContract
{
    event Action? Loaded;
    void SetPlatformCommandPump(Action processPlatformCommands);
    void SetCloseRequest(Func<bool> requestClose);
    void SetPlatformInputPoller(Action pollPlatformInput);
}

/// <summary>
///     Composition-facing control contract for the Core engine loop.
/// </summary>
/// <remarks>
///     Mirrors exactly the runtime control operations Composition orchestrates. The
///     concrete <c>EngineLoop</c> implementation, its threading and disposal semantics
///     remain internal to Core and unchanged.
/// </remarks>
public interface IEngineLoopContract
{
    IEngineLoopLifecycleContract Lifecycle { get; }
    void Run();
    void ConfigureGameThread(
        Action                       initializeGame,
        Action<PlatformInputEvent>   applyInputEvent,
        Action<WindowSettingsChange> applyWindowSettings,
        Action                       processGameBoundary
        );
    void ConfigureRenderThread(
        Action<RenderPresentationChange> applyPresentationChange,
        Action                           disposeRenderResources
        );
    void ConfigureRenderRate(double hz);
    bool PostGameAction(Action action);
    bool PostWindowConfiguration(WindowSettingsChange change);
    bool PostPlatformInputEvent(PlatformInputEvent inputEvent);
    void WakeGameThread();
    void StartWorkerPool();
    void StartRenderThread();
    void StartGameThread();
    void StopGameThread();
    void StopRenderThread();
    void StopWorkerPool();
    void BindRuntimeShutdown(Action runtimeShutdown);
    void BindRuntimeCompletion(Action runtimeCompletion);
    void BindRuntimeDisposal(Action runtimeDisposal);
    void DisposeLifecycleSystems();
}

/// <summary>Game-to-engine tick adapter contract (variable and fixed step).</summary>
public interface IGameLifecycleAdapterContract : ITickable, IFixedTickable;

/// <summary>Neutral creation payload for one engine loop instance.</summary>
public sealed record EngineLoopCreationData(
    IEventBus                  EventBus,
    IEngineTime                EngineTime,
    ITimeUpdater               TimeUpdater,
    IEngineLoopWindowContract? Window,
    WindowId                   WindowId,
    IEngineThreadingContext    Threading,
    IEngineWorkerPool          WorkerPool,
    ILogger                    Logger,
    IEngineDiagnosticsSink?    Diagnostics
    );

/// <summary>
///     Core-owned runtime creation factory consumed by Composition.
/// </summary>
/// <remarks>
///     Every runtime object Composition orchestrates is created through this factory and
///     returned as a contract. Concrete runtime implementations stay internal to Core;
///     no <c>InternalsVisibleTo</c> is required. Ownership of each created resource is
///     transferred to Composition exactly as before.
/// </remarks>
public interface IEngineRuntimeFactory
{
    int DefaultWorkerCount { get; }
    IEngineThreadingContext CreateThreadingContext();
    IEngineWorkerPool CreateWorkerPool(
        IEngineThreadingContext threading,
        ILogger                 logger,
        int                     workerCount
        );
    IEngineDiagnosticsSink CreateDiagnosticsSink();
    IEngineGameThreadServices CreateGameThreadServices();
    IEngineOrchestratorContract CreateOrchestrator(ILogger logger);
    IEventBus CreateEventBus();
    IEngineLoopWindowContract CreateLoopWindow(IWindowDevice device);
    IEngineLoopContract CreateLoop(EngineLoopCreationData data);
    IGameLifecycleAdapterContract CreateGameAdapter(IGame game, IGameContext context);
    IRuntimeSettings CreateRuntimeSettingsAdapter(
        Func<WindowSettingsChange, RuntimeSettingsChangeResult> updateWindow,
        Func<RuntimeSettingsChangeResult>                       persist
        );
    IEngineLoopRegistry CreateLoopRegistry(IEngineLoopLifecycleContract lifecycle);
}