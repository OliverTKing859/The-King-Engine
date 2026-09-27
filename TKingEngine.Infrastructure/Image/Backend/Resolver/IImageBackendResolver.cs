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
