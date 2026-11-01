using TKingEngine.Modules.Mesh.Domain;
using TKingEngine.Graphics.Resources;

namespace TKingEngine.Modules.Mesh.Manager
{
    /// <summary>
    ///     Verknüpft ein internes Mesh mit seinen API-neutralen GPU-Buffer-Ressourcen.
    /// </summary>
    internal sealed class MeshGpuResource : IDisposable
    {
        private bool _isDisposed;

        public MeshGpuResource(
            MeshData mesh,
            GraphicsBuffer vertexBuffer,
            GraphicsBuffer? indexBuffer)
        {
            Mesh = mesh ?? throw new ArgumentNullException(nameof(mesh));
            VertexBuffer = vertexBuffer ?? throw new ArgumentNullException(nameof(vertexBuffer));
            IndexBuffer = indexBuffer;
        }

        public MeshData Mesh { get; }

        public GraphicsBuffer VertexBuffer { get; }

        public GraphicsBuffer? IndexBuffer { get; }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            IndexBuffer?.Dispose();
            VertexBuffer.Dispose();
            _isDisposed = true;
        }
    }
}
