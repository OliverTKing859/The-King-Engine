using TKingEngine.Graphics.Binding;

using TKingEngine.Mathematics.Albredo;

namespace TKingEngine.Modules.Renderer.Queue
{
    internal sealed class RenderQueue
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly List<RenderObject> objects = new();

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public IReadOnlyList<RenderObject> Objects => objects;

        // ════════════════════════════════════════════════════════════════════════════════
        // RENDER QUEUE OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        public void Enqueue(GraphicsBinding binding, Mat4x4<float> model)
        {
            ArgumentNullException.ThrowIfNull(binding);

            objects.Add(new RenderObject(binding, model));
        }

        public void Clear()
            => objects.Clear();
    }

    internal readonly record struct RenderObject(
        GraphicsBinding Binding,
        Mat4x4<float>   Model
    );
}
