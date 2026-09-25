using System;

using TKingEngine.API.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Image.Backend.Context
{
    internal sealed class ImageBackendContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ImageBackendContext(ILogger logger)
        {
            Logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public ILogger Logger { get; }
    }
}
