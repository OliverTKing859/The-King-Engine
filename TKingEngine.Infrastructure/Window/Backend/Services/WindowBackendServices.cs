using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Internal.Window.Config;

using TKingEngine.Infrastructure.Window.Backend.Context;
using TKingEngine.Infrastructure.Window.Backend.Resolver;

namespace TKingEngine.Infrastructure.Window.Backend.Services
{
    /// <summary>Infrastructure composition service for interchangeable Window backends.</summary>
    public sealed class WindowBackendServices : IWindowBackendServices
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND RESOLVER CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        public IWindowBackendResolver CreateResolver(
            WindowCreationData creation,
            ILogger            logger
            )
        {
            ArgumentNullException.ThrowIfNull(creation);
            ArgumentNullException.ThrowIfNull(logger);

            return new WindowBackendResolver(
                logger,
                new WindowBackendContext(creation)
                );
        }
    }
}
