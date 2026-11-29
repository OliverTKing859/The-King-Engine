using TKingEngine.Infrastructure.Graphics.Backend;
using TKingEngine.Internal.Graphics.Settings;

namespace TKingEngine.Infrastructure.Graphics.Backend.Resolver
{
    /// <summary>Contract for resolving concrete graphics backend implementations.</summary>
    internal interface IGraphicsBackendResolver
    {
        IGraphicsBackend Resolve(GraphicsSettings settings);
    }
}
