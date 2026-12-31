using TKingEngine.Internal.Graphics.Config;

using TKingEngine.Neutral.Graphics.Presentation;

namespace TKingEngine.Infrastructure.Graphics.Backend.Context
{
    /// <summary>Technical construction context for a graphics backend.</summary>
    public sealed class GraphicsBackendContext
    {
        public PresentationDescription Surface { get; }
        public GraphicsConfig Config { get; }

        public GraphicsBackendContext(
            PresentationDescription surface,
            GraphicsConfig          config
            )
        {
            Surface = surface;
            Config  = config;
        }
    }
}
