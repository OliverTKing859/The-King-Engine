using TKingEngine.Neutral.Graphics.Buffer;

namespace TKingEngine.Modules.Renderer.Overlay
{
    /// <summary>
    ///     Pooled vertex/index buffer pair with capacity tracking and deferred disposal.
    /// </summary>
    internal sealed class OverlayBufferPair : IDisposable
    {
        public  GraphicsBuffer Vertex;
        public  GraphicsBuffer Index;
        public  ulong          VertexCapacityBytes;
        public  ulong          IndexCapacityBytes;
        private bool           _isDisposed;

        public OverlayBufferPair(GraphicsBuffer vertex, GraphicsBuffer index)
        {
            Vertex              = vertex;
            Index               = index;
            VertexCapacityBytes = vertex.Descriptor.SizeInBytes;
            IndexCapacityBytes  = index.Descriptor.SizeInBytes;
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
            Vertex.Dispose();
            Index.Dispose();
        }
    }
}