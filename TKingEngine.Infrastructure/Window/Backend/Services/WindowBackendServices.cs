using System;

using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Infrastructure.Window.Backend.Resolver;
using TKingEngine.Infrastructure.Window.Backend.Context;

using TKingEngine.Internal.Window.Config;

namespace TKingEngine.Infrastructure.Window.Backend.Services
{
    /// <summary>Infrastructure composition service for interchangeable Window backends.</summary>
    internal sealed class WindowBackendServices : IWindowBackendServices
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
