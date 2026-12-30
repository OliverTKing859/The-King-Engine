using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Graphics.Config;

using TKingEngine.Infrastructure.Graphics.Backend.Resolver;

using TKingEngine.Neutral.Graphics.Presentation;

namespace TKingEngine.Infrastructure.Graphics.Backend.Services
{
    /// <summary>Contract for composing graphics backend resolver instances.</summary>
    [ModuleContractPolicy("Engine", "Graphics")]
    public interface IGraphicsBackendServices
    {
        IGraphicsBackendResolver CreateResolver(
            PresentationDescription surface,
            GraphicsConfig          config,
            ILogger                 logger
            );
    }
}
