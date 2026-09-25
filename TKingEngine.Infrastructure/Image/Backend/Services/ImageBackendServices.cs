using System;

using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Infrastructure.Image.API.Wrapper;
using TKingEngine.Infrastructure.Image.Backend.Context;
using TKingEngine.Infrastructure.Image.Backend.Resolver;

using TKingEngine.Internal.Image;

namespace TKingEngine.Infrastructure.Image.Backend.Services
{
    internal sealed class ImageBackendServices : IImageBackendServices
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // IMAGE SERVICE CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        public IImageService CreateService(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            var context = new ImageBackendContext(logger);
            var backend = new ImageBackendResolver(context).Resolve();

            return new ImageServiceWrapper(backend);
        }
    }
}
