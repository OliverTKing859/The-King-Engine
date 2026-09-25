using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Infrastructure.Window.Backend.Resolver;

using TKingEngine.Internal.Window.Config;

namespace TKingEngine.Infrastructure.Window.Backend.Services
{
    /// <summary>Composition entry point for creating Window backend resolvers.</summary>
    internal interface IWindowBackendServices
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
