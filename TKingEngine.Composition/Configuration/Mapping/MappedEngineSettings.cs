using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Window.Config;

namespace TKingEngine.Composition.Configuration.Mapping
{
    /// <summary>Typed engine settings produced from one parsed settings document.</summary>
    internal sealed record MappedEngineSettings(
        WindowConfig Window,
        GraphicsConfig Graphics);
}
