using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Internal.Image;

using TKingEngine.Infrastructure.Image.Backend.Context;
using TKingEngine.Infrastructure.Image.Backend.Resolver;

namespace TKingEngine.Infrastructure.Image.Backend.Services
{
    public sealed class ImageBackendServices : IImageBackendServices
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
