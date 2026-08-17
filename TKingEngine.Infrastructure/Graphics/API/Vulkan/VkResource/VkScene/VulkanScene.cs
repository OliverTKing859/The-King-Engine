using Silk.NET.Vulkan;

using System;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResource.VkMesh;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResource.VkVertexBuffer;
using TKingEngine.Internal.Graphics;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResource.VkScene
{
    /// <summary>
    ///     🌄 <b>Vulkan scene container</b> holding references
    ///     to renderable mesh resources during runtime.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Acts as a central composition root for renderable geometry, initializing validation structures
    ///         and holding references to active GPU mesh resources required during frame execution.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="VulkanMesh"/>
    ///         <seealso cref="VulkanVertexBuffer"/>
    ///         <seealso cref="IDisposable"/>
    ///     </para>
    /// </remarks>
    internal sealed class VulkanScene : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger instance.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category for Vulkan operations.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        /// <summary>🧭 <i>Logging Context identifier for scenes.</i></summary>
        private static readonly string      LogContext  = "Scene";

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎲 Primary triangle mesh resource contained within the scene.</summary>
        public VulkanMesh TriangleMesh { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ TODO:
        // ═══ Support multiple meshes

        // ═══ TODO:
        // ═══ Support indexed meshes

        // ═══ TODO:
        // ═══ Support materials and textures

        // ═══ TODO:
        // ═══ Support scene graph hierarchy

        // ═══ TODO:
        // ═══ Support entity/component integration
        // ════════════════════════════════════════════════════════════════════════════════

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of <see cref="VulkanScene"/> and allocates default test geometry resources.
        /// </summary>
        /// <param name="vkApi">🛠️ <i>Vulkan API entry point function bindings.</i></param>
        /// <param name="vkDevice">🔌 <i>Logical device handle for resource allocation.</i></param>
        /// <param name="physicalDevice">📼 <i>Physical GPU handle used during memory configuration.</i></param>
        /// <param name="logger">🖨️ <i>Diagnostic logger for scene management events.</i></param>
        public VulkanScene(
            Vk             vkApi,
            Device         vkDevice,
            PhysicalDevice physicalDevice,
            ILogger        logger
            )
        {
            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "Creating default Vulkan scene."
            );

            // ═══ Temporary validation geometry
            // ═══ Used to verify the Vulkan rendering pipeline
            Vertex[] triangleVertices =
            {
                new() { Position = new(-0.5f, 0.5f), Color = new (1,0,0) },
                new() { Position = new( 0.5f, 0.5f), Color = new (0,1,0) },
                new() { Position = new( 0.0f,-0.5f), Color = new (0,0,1) }
            };

            // ═══ Upload triangle vertex data to GPU memory
            var vertexBuffer = new VulkanVertexBuffer(
                vkApi,
                vkDevice,
                physicalDevice,
                triangleVertices,
                logger
            );

            // ═══ Create scene mesh using the uploaded vertex buffer
            TriangleMesh = new VulkanMesh(vertexBuffer, 3);

            logger.Info(
                LogCategory,
                LogContext,
                "Default triangle scene created successfully."
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Disposes managed mesh resources and cleans up allocated GPU scene assets.
        /// </summary>
        public void Dispose()
        {
            TriangleMesh.Dispose();

            logger.Debug(
                LogCategory,
                LogContext,
                "Scene resources destroyed."
            );
        }
    }
}
