using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Internal.Image;

namespace TKingEngine.Infrastructure.Image.Backend.Services
{
    internal interface IImageBackendServices
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // IMAGE SERVICE CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        IImageService CreateService(ILogger logger);
    }
}
