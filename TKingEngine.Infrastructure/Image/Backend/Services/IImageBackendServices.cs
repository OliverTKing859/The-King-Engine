using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Internal.Image;
using TKingEngine.Internal.Composition;

namespace TKingEngine.Infrastructure.Image.Backend.Services
{
    [ModuleServiceContract("Engine", "Texture")]
    internal interface IImageBackendServices
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // IMAGE SERVICE CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        IImageService CreateService(ILogger logger);
    }
}
