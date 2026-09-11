using System;

using TKingEngine.API.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Image.Backend.Context
{
    internal sealed class ImageBackendContext
    {
        public ImageBackendContext(ILogger logger)
        {
            Logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public ILogger Logger { get; }
    }
}
