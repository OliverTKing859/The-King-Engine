using Silk.NET.Vulkan;
using System;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Vertex;

using TKingEngine.Infrastructure.Graphics.Vulkan.Resources.Buffers.VertexBuffer;
using TKingEngine.Infrastructure.Graphics.Vulkan.Resources.Mesh;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Scene
{
    public sealed class VulkanScene : IDisposable
    {
        public VulkanMesh TriangleMesh { get; }

        public VulkanScene(
            Vk vkApi,
            Device vkDevice,
            PhysicalDevice physicalDevice
            )
        {
            Vertex[] triangleVertices =
            {
                new() { Position = new(-0.5f, 0.5f), Color = new (1,0,0) },
                new() { Position = new( 0.5f, 0.5f), Color = new (0,1,0) },
                new() { Position = new( 0.0f,-0.5f), Color = new (0,0,1) }
            };

            var vertexBuffer =
                new VulkanVertexBuffer(vkApi, vkDevice, physicalDevice, triangleVertices);

            TriangleMesh = new VulkanMesh(vertexBuffer, 3);
        }

        public void Dispose()
        {
            TriangleMesh.Dispose();
        }
    }
}
