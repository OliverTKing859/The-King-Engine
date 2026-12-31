using TKingEngine.Internal.Mesh.Data;

using TKingEngine.Neutral.Graphics.Binding.Buffer;
using TKingEngine.Neutral.Graphics.Buffer;
using TKingEngine.Neutral.Graphics.Pipeline;

namespace TKingEngine.Modules.Mesh.Manager
{
    /// <summary>
    ///     Links an internal mesh with its backend-neutral GPU buffer resources.
    ///     Pre-builds and caches the <see cref="GraphicsBufferBinding"/> so the render
    ///     thread never re-allocates it per frame.
    /// </summary>
    internal sealed class MeshGpuResource : IDisposable
    {
        private bool _isDisposed;

        public MeshData Mesh { get; }

        public GraphicsBuffer VertexBuffer { get; }

        public GraphicsBuffer? IndexBuffer { get; }

        /// <summary>Pre-built, immutable binding reused every render frame.</summary>
        public GraphicsBufferBinding Binding { get; }

        public MeshGpuResource(
            MeshData        mesh,
            GraphicsBuffer  vertexBuffer,
            GraphicsBuffer? indexBuffer
            )
        {
            Mesh         = mesh         ?? throw new ArgumentNullException(nameof(mesh));
            VertexBuffer = vertexBuffer ?? throw new ArgumentNullException(nameof(vertexBuffer));
            IndexBuffer  = indexBuffer;

            Binding = BuildBinding(
                mesh,
                vertexBuffer,
                indexBuffer
                );
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            IndexBuffer?.Dispose();
            VertexBuffer.Dispose();
            _isDisposed = true;
        }

        private static GraphicsBufferBinding BuildBinding(
            MeshData        mesh,
            GraphicsBuffer  vertexBuffer,
            GraphicsBuffer? indexBuffer
            )
            => new(
                vertexBuffer,
                indexBuffer,
                new GraphicsVertexLayout(
                    mesh.LayoutDefinition.Elements,
                    mesh.LayoutDefinition.Stride
                    )
                );
    }
}
