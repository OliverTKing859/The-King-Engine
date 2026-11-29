using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Infrastructure.Graphics.Backend.Context;
using TKingEngine.Internal.Graphics.Settings;

namespace TKingEngine.Infrastructure.Graphics.Backend
{
    /// <summary>Creates concrete graphics backends for the current graphics context.</summary>
    internal interface IGraphicsBackendFactory
    {
        IGraphicsBackend Create(
            GraphicsBackendContext context,
            GraphicsSettings       settings,
            ILogger                logger
        );
    }
}
