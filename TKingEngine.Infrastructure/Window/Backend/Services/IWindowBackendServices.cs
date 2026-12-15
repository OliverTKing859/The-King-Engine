using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Infrastructure.Window.Backend.Resolver;

using TKingEngine.Internal.Window.Config;
using TKingEngine.Internal.Composition;

namespace TKingEngine.Infrastructure.Window.Backend.Services
{
    /// <summary>Composition entry point for creating Window backend resolvers.</summary>
    [ModuleServiceContract("Engine", "Window")]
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
