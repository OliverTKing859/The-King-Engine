using TKingEngine.Infrastructure.Image.Integration.StbImage;

namespace TKingEngine.Infrastructure.Image.Backend.Resolver
{
    public interface IImageBackendResolver
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND RESOLUTION
        // ════════════════════════════════════════════════════════════════════════════════
        IImageBackend Resolve();
    }
}
