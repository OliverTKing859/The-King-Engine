using Silk.NET.Vulkan;
using VkDeviceHandle = global::Silk.NET.Vulkan.Device;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkResource.VkMesh;
using TKingEngine.Graphics.API.SilkNet.Vulkan.VkResource.VkVertexBuffer;
using TKingEngine.Internal.Mesh.Data;

namespace TKingEngine.Graphics.API.SilkNet.Vulkan.Legacy
{
    /// <summary>
    ///     Explicit legacy demo geometry retained only to validate the current Vulkan runtime path.
    /// </summary>
    internal sealed class VulkanDemoGeometry : IDisposable
    {
        private readonly ILogger logger;
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        private static readonly string LogContext = nameof(VulkanDemoGeometry);

        public VulkanMesh TriangleMesh { get; }

        public VulkanDemoGeometry(
            Vk             vkApi,
            VkDeviceHandle vkDevice,
            PhysicalDevice physicalDevice,
            ILogger        logger)
        {
            this.logger = logger;

            logger.Debug(LogCategory, LogContext, "Creating legacy Vulkan demo geometry.");

            Vertex[] triangleVertices =
            {
                new() { Position = new(-0.5f, 0.5f), Color = new(1, 0, 0) },
                new() { Position = new( 0.5f, 0.5f), Color = new(0, 1, 0) },
                new() { Position = new( 0.0f,-0.5f), Color = new(0, 0, 1) }
            };

            var vertexBuffer = new VulkanVertexBuffer(
                vkApi,
                vkDevice,
                physicalDevice,
                triangleVertices,
                logger);

            TriangleMesh = new VulkanMesh(vertexBuffer, 3);

            logger.Info(LogCategory, LogContext, "Legacy Vulkan demo geometry created.");
        }

        public void Dispose()
        {
            TriangleMesh.Dispose();
            logger.Debug(LogCategory, LogContext, "Legacy Vulkan demo geometry destroyed.");
        }
    }
}
