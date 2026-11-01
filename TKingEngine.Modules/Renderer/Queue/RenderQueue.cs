using TKingEngine.Graphics.Binding.Buffer;
using TKingEngine.Graphics.Binding.Resource;
using TKingEngine.Graphics.Pipeline;

using TKingEngine.Mathematics.Albredo;

namespace TKingEngine.Modules.Renderer.Queue
{
    internal sealed class RenderQueue
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly List<RenderObject> _objects = new();

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public IReadOnlyList<RenderObject> Objects => _objects;

        // ════════════════════════════════════════════════════════════════════════════════
        // RENDER QUEUE OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        public void Enqueue(
            GraphicsBufferBinding       geometry,
            uint                        vertexCount,
            uint                        indexCount,
            GraphicsResourceSet?        resources,
            GraphicsPipelineDescription pipeline,
            Mat4x4<float>               model
)
        {
            ArgumentNullException.ThrowIfNull(geometry);
            ArgumentNullException.ThrowIfNull(pipeline);

            _objects.Add(new RenderObject(geometry, vertexCount, indexCount, resources, pipeline, model));
        }

        public void Clear()
            => _objects.Clear();
    }

    internal readonly record struct RenderObject(
        GraphicsBufferBinding      Geometry,
        uint                       VertexCount,
        uint                       IndexCount,
        GraphicsResourceSet?       Resources,
        GraphicsPipelineDescription Pipeline,
        Mat4x4<float>              Model
    );
}
