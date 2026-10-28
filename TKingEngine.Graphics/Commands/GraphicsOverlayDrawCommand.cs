using TKingEngine.Graphics.Binding.Buffer;
using TKingEngine.Graphics.Binding.Resource;
using TKingEngine.Graphics.Commands.Overlay;
using TKingEngine.Graphics.Pipeline;

namespace TKingEngine.Graphics.Commands
{
    /// <summary>
    ///     Backend-neutral overlay draw request produced by the renderer.
    /// </summary>
    internal readonly record struct GraphicsOverlayDrawCommand(
        GraphicsBufferBinding       Geometry,
        GraphicsResourceSet?        Resources,
        GraphicsPipelineDescription Pipeline,
        GraphicsOverlayCommand      Overlay);
}
