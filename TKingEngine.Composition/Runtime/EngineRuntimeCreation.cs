using TKingEngine.API.Core.Event;
using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Threading;

using TKingEngine.Core.Runtime.Contracts;

namespace TKingEngine.Composition.Runtime;

/// <summary>Core runtime objects created for one composition, owned by Composition.</summary>
internal sealed record EngineRuntimeCore(
    IEngineThreadingContext     Threading,
    IEngineWorkerPool           WorkerPool,
    IEngineDiagnosticsSink      Diagnostics,
    IEngineGameThreadServices   GameThreadServices,
    IEngineOrchestratorContract Orchestrator,
    IEventBus                   EventBus
    );

/// <summary>
///     Runtime Creation responsibility: creates the engine runtime core exclusively through
///     the Core runtime factory. Concrete runtime implementations remain internal to Core.
/// </summary>
internal static class EngineRuntimeCreation
{
    public static EngineRuntimeCore Create(IEngineRuntimeFactory factory, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(logger);

        IEngineThreadingContext threading = factory.CreateThreadingContext();
        IEngineWorkerPool workerPool = factory.CreateWorkerPool(
            threading,
            logger,
            factory.DefaultWorkerCount
            );
        IEngineDiagnosticsSink diagnostics = factory.CreateDiagnosticsSink();
        IEngineGameThreadServices gameThreadServices = factory.CreateGameThreadServices();
        IEngineOrchestratorContract orchestrator = factory.CreateOrchestrator(logger);
        IEventBus eventBus = factory.CreateEventBus();

        return new EngineRuntimeCore(
            threading,
            workerPool,
            diagnostics,
            gameThreadServices,
            orchestrator,
            eventBus
            );
    }
}