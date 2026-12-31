using TKingEngine.Mathematics.Albredo;

using TKingEngine.Neutral.Graphics.Binding.Buffer;
using TKingEngine.Neutral.Graphics.Binding.Resource;
using TKingEngine.Neutral.Graphics.Pipeline;
using TKingEngine.Neutral.Graphics.Shader.Pipeline.State;

namespace TKingEngine.Neutral.Graphics.Commands.Draw
{
    /// <summary>
    /// Backend-neutral draw request produced by the renderer.
    /// </summary>
    public readonly record struct GraphicsDrawCommand(
        uint                        VertexCount,
        uint                        IndexCount,
        GraphicsBufferBinding       Geometry,
        GraphicsResourceSet?        Resources,
        GraphicsPipelineDescription Pipeline,
        Mat4x4<float>               Model,
        Mat4x4<float>               View,
        Mat4x4<float>               Projection,
        GraphicsPolygonMode         PolygonMode   = GraphicsPolygonMode.Fill,
        GraphicsPrimitiveTopology   Topology      = GraphicsPrimitiveTopology.TriangleList,
        uint                        InstanceCount = 0
        );
}
