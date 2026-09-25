using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;

using TKingEngine.Graphics.Binding;

using TKingEngine.Mathematics.Albredo;

namespace TKingEngine.Modules.Renderer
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
        public void Enqueue(IMesh mesh, IMaterial material, GraphicsBinding binding, Mat4x4<float> model)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            ArgumentNullException.ThrowIfNull(material);
            ArgumentNullException.ThrowIfNull(binding);

            objects.Add(new RenderObject(mesh, material, binding, model));
        }

        public void Clear()
            => objects.Clear();
    }

    internal readonly record struct RenderObject(
        IMesh           Mesh,
        IMaterial       Material,
        GraphicsBinding Binding,
        Mat4x4<float>   Model
    );
}
