using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Infrastructure.Window.Backend.Resolver;

namespace TKingEngine.Infrastructure.Window.Backend.Services
{
    /// <summary>Composition entry point for creating Window backend resolvers.</summary>
    internal interface IWindowBackendServices
    {
        IWindowBackendResolver CreateResolver(
            WindowCreationData creation,
            ILogger logger);
    }
}
