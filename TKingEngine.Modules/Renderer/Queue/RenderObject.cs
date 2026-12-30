using TKingEngine.Mathematics.Albredo;

using TKingEngine.Neutral.Graphics.Binding.Buffer;
using TKingEngine.Neutral.Graphics.Binding.Resource;
using TKingEngine.Neutral.Graphics.Pipeline;

namespace TKingEngine.Modules.Renderer.Queue
{
    /// <summary>A single queued render submission waiting for execution.</summary>
    internal readonly record struct RenderObject(
        GraphicsBufferBinding       Geometry,
        uint                        VertexCount,
        uint                        IndexCount,
        GraphicsResourceSet?        Resources,
        GraphicsPipelineDescription Pipeline,
        Mat4x4<float>               Model
        );
}
