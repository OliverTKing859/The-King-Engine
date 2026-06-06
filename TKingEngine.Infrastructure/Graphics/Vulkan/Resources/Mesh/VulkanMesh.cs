using System;

using TKingEngine.Infrastructure.Graphics.Vulkan.Resources.Buffers.VertexBuffer;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Resources.Mesh
{
    public sealed class VulkanMesh : IDisposable
    {
        public VulkanVertexBuffer VertexBuffer { get; }
        public uint VertexCount { get; }

        public VulkanMesh(VulkanVertexBuffer vertexBuffer, uint vertexCount)
        {
            VertexBuffer = vertexBuffer;
            VertexCount = vertexCount;
        }

        public void Dispose()
        {
            VertexBuffer.Dispose();
        }
    }
}
