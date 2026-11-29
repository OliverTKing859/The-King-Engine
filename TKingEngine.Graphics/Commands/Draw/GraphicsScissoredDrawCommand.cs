using TKingEngine.Graphics.Binding.Buffer;
using TKingEngine.Graphics.Binding.Resource;
using TKingEngine.Graphics.Pipeline;

namespace TKingEngine.Graphics.Commands.Draw
{
    /// <summary>
    ///     Backend-neutral draw request for sub-range indexed geometry with per-command scissor clipping.
    ///     Suitable for any rendering that uses a shared vertex/index buffer, requires clip regions,
    ///     and does not carry per-draw transformation push constants.
    /// </summary>
    internal readonly record struct GraphicsScissoredDrawCommand(
        GraphicsBufferBinding       Geometry,
        GraphicsResourceSet?        Resources,
        GraphicsPipelineDescription Pipeline,
        GraphicsDrawRange           Range);
}
