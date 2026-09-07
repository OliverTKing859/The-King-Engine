using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Graphics.Data;

using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Graphics.Settings;

namespace TKingEngine.Graphics.Backend
{
    /// <summary>
    ///     Creates a backend from neutral configuration and presentation-surface data.
    /// </summary>
    internal interface IGraphicsBackendFactory
    {
        IGraphicsBackend Create(
            GraphicsSettings settings,
            GraphicsConfig config,
            GraphicsSurfaceInfo surface,
            ILogger logger
        );
    }
}
