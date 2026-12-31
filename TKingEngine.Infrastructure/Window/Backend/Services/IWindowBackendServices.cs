using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Window.Config;

using TKingEngine.Infrastructure.Window.Backend.Resolver;

namespace TKingEngine.Infrastructure.Window.Backend.Services
{
    /// <summary>Composition entry point for creating Window backend resolvers.</summary>
    [ModuleContractPolicy("Engine", "Window")]
    public interface IWindowBackendServices
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND RESOLVER CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        IWindowBackendResolver CreateResolver(
            WindowCreationData creation,
            ILogger            logger
            );
    }
}
