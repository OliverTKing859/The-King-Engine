using TKingEngine.API.Core.Event;

using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Threading;

using TKingEngine.Core.Services;

namespace TKingEngine.Composition.Registration;

/// <summary>Registers the engine runtime services required by the module composition.</summary>
/// <remarks>
/// Backend services are registered by their owning modules through
/// <see cref="IBackendServiceRegistrar"/> (A3); Composition does not reference concrete
/// backend implementations or neutral backend contracts directly.
/// </remarks>
internal sealed class ServiceRegistration
{
    public void Register(
        IServiceRegistry          services,
        IEventBus                 eventBus,
        IEngineThreadingContext   threading,
        IEngineWorkerPool         workerPool,
        IEngineDiagnosticsSink    diagnostics,
        IEngineGameThreadServices gameThreadServices
        )
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(eventBus);
        ArgumentNullException.ThrowIfNull(threading);
        ArgumentNullException.ThrowIfNull(workerPool);
        ArgumentNullException.ThrowIfNull(diagnostics);
        ArgumentNullException.ThrowIfNull(gameThreadServices);

        services.Register<IEventBus>(eventBus);
        services.Register<IEngineThreadingContext>(threading);
        services.Register<IEngineWorkerPool>(workerPool);
        services.Register<IEngineDiagnosticsSink>(diagnostics);
        services.Register<IEngineGameThreadServices>(gameThreadServices);
    }
}