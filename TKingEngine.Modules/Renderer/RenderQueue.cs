using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;

namespace TKingEngine.Modules.Renderer
{
    internal sealed class RenderQueue
    {
        private readonly List<RenderObject> objects = new();

        public IReadOnlyList<RenderObject> Objects => objects;

        public void Enqueue(IMesh mesh, IMaterial material)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            ArgumentNullException.ThrowIfNull(material);
            objects.Add(new RenderObject(mesh, material));
        }

        public void Clear() => objects.Clear();
    }

    internal readonly record struct RenderObject(IMesh Mesh, IMaterial Material);
}
