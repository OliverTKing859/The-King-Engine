using TKingEngine.API.Core.Event;
using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Loop.Registry;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Window.Device;

using TKingEngine.Core.Context;
using TKingEngine.Core.Events;
using TKingEngine.Core.Game;
using TKingEngine.Core.Game.Adapter;
using TKingEngine.Core.Lifecycle;
using TKingEngine.Core.Loop;
using TKingEngine.Core.Loop.Registry;
using TKingEngine.Core.Orchestrator;
using TKingEngine.Core.Runtime.Contracts;
using TKingEngine.Core.Threading;

namespace TKingEngine.Core.Runtime;

/// <summary>
///     Core-owned runtime creation factory. Creates the internal runtime implementations
///     and exposes them to Composition exclusively as contracts.
/// </summary>
/// <remarks>
///     The factory is the single runtime creation boundary for Composition. Concrete
///     runtime types remain internal; the casts below are safe because every contract
///     instance handed to Composition originates from this factory.
/// </remarks>
public sealed class EngineRuntimeFactory : IEngineRuntimeFactory
{
    /// <summary>Shared factory instance used by Composition.</summary>
    public static IEngineRuntimeFactory Instance { get; } = new EngineRuntimeFactory();

    public int DefaultWorkerCount => WorkerPool.DefaultWorkerCount;

    public IEngineThreadingContext CreateThreadingContext()
        => new EngineThreadingContext();

    public IEngineWorkerPool CreateWorkerPool(
        IEngineThreadingContext threading,
        ILogger                 logger,
        int                     workerCount
        )
        => new WorkerPool(
            (EngineThreadingContext)threading,
            logger,
            workerCount
            );

    public IEngineDiagnosticsSink CreateDiagnosticsSink()
        => new EngineDiagnosticsSink();

    public IEngineGameThreadServices CreateGameThreadServices()
        => new EngineGameThreadServices();

    public IEngineOrchestratorContract CreateOrchestrator(ILogger logger)
        => EngineOrchestrator.Create(logger);

    public IEventBus CreateEventBus()
        => new EventBus();

    public IEngineLoopWindowContract CreateLoopWindow(IWindowDevice device)
        => new EngineLoopWindowAdapter(device);

    public IEngineLoopContract CreateLoop(EngineLoopCreationData data)
        => new EngineLoop(
            new EngineContext(
                data.EventBus,
                data.EngineTime,
                data.EngineTime,
                data.EngineTime
                ),
            data.TimeUpdater,
            (IEngineLoopWindow?)data.Window,
            data.WindowId,
            (EngineThreadingContext)data.Threading,
            (WorkerPool)data.WorkerPool,
            data.Logger,
            data.Diagnostics
            );

    public IGameLifecycleAdapterContract CreateGameAdapter(IGame game, IGameContext context)
        => new GameLifecycleAdapter(game, context);

    public IRuntimeSettings CreateRuntimeSettingsAdapter(
        Func<WindowSettingsChange, RuntimeSettingsChangeResult> updateWindow,
        Func<RuntimeSettingsChangeResult>                       persist
        )
        => new RuntimeSettingsAdapter(updateWindow, persist);

    public IEngineLoopRegistry CreateLoopRegistry(IEngineLoopLifecycleContract lifecycle)
        => new EngineLoopRegistry((EngineLifecycle)lifecycle);
}