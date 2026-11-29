using TKingEngine.Infrastructure.Image.Integration.StbImage;

namespace TKingEngine.Infrastructure.Image.Backend.Resolver
{
    internal interface IImageBackendResolver
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND RESOLUTION
        // ════════════════════════════════════════════════════════════════════════════════
        IImageBackend Resolve();
    }
}
