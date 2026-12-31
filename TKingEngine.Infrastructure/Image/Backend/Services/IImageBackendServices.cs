using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Image;

namespace TKingEngine.Infrastructure.Image.Backend.Services
{
    [ModuleContractPolicy("Engine", "Texture")]
    public interface IImageBackendServices
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // IMAGE SERVICE CREATION
        // ════════════════════════════════════════════════════════════════════════════════
        IImageService CreateService(ILogger logger);
    }
}
