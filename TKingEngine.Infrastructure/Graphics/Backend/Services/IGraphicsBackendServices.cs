using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Infrastructure.Graphics.Backend.Resolver;
using TKingEngine.Graphics.Presentation;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Composition;

namespace TKingEngine.Infrastructure.Graphics.Backend.Services
{
    /// <summary>Contract for composing graphics backend resolver instances.</summary>
    [ModuleServiceContract("Engine", "Graphics")]
    internal interface IGraphicsBackendServices
    {
        IGraphicsBackendResolver CreateResolver(
            PresentationDescription surface,
            GraphicsConfig          config,
            ILogger                 logger
        );
    }
}
