using TKingEngine.API.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Image.Backend.Context
{
    internal sealed class ImageBackendContext
    {

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public ILogger Logger { get; }
        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ImageBackendContext(ILogger logger)
        {
            Logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }
    }
}
