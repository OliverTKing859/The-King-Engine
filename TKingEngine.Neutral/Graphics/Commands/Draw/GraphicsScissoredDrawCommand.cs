using TKingEngine.Neutral.Graphics.Binding.Buffer;
using TKingEngine.Neutral.Graphics.Binding.Resource;
using TKingEngine.Neutral.Graphics.Pipeline;

namespace TKingEngine.Neutral.Graphics.Commands.Draw
{
    /// <summary>
    ///     Backend-neutral draw request for sub-range indexed geometry with per-command scissor clipping.
    ///     Suitable for any rendering that uses a shared vertex/index buffer, requires clip regions,
    ///     and does not carry per-draw transformation push constants.
    /// </summary>
    public readonly record struct GraphicsScissoredDrawCommand(
        GraphicsBufferBinding       Geometry,
        GraphicsResourceSet?        Resources,
        GraphicsPipelineDescription Pipeline,
        GraphicsDrawRange           Range
        );
}
