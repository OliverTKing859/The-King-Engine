using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Graphics.Backend.Context;

using TKingEngine.Internal.Graphics.Settings;

namespace TKingEngine.Graphics.Backend
{
    /// <summary>
    ///     Creates concrete graphics backends for the current engine graphics context.
    /// </summary>
    /// <remarks>
    ///     This contract prepares the backend layer for a future factory-based composition model.
    ///     The existing resolver-based runtime path remains valid during the migration.
    /// </remarks>
    internal interface IGraphicsBackendFactory
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        IGraphicsBackend Create(
            GraphicsBackendContext context,
            GraphicsSettings       settings,
            ILogger                logger
        );
    }
}
