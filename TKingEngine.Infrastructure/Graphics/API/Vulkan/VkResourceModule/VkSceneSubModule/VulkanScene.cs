using Silk.NET.Vulkan;

using System;

using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.Resources;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResourceModule.VkMeshSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResourceModule.VkVertexBufferSubModule;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResourceModule.VkSceneSubModule
{
    /// <summary>
    ///     Represents a Vulkan scene and owns all renderable resources
    ///     required by that scene.
    ///     <para>
    ///         Currently creates and manages a single test triangle mesh used
    ///         for validating the Vulkan rendering pipeline.
    ///     </para>
    ///     <para>
    ///         Future versions may contain multiple meshes, materials, textures,
    ///         descriptor resources, and scene graph data.
    ///     </para>
    /// </summary>
    public sealed class VulkanScene : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "Scene";

        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Gets the triangle mesh currently stored in the scene.
        ///     <para>
        ///         Used as a temporary validation mesh while the Vulkan renderer
        ///         is under development.
        ///     </para>
        /// </summary>
        public VulkanMesh TriangleMesh { get; }

        // ════════════════════════════════════════════════════════════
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
        // ════════════════════════════════════════════════════════════

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new Vulkan scene and creates the default
        ///     test geometry required for rendering validation.
        /// </summary>
        /// <param name="vkApi">
        ///     Vulkan API entry point.
        /// </param>
        /// <param name="vkDevice">
        ///     Logical Vulkan device used for resource creation.
        /// </param>
        /// <param name="physicalDevice">
        ///     Physical Vulkan device used for memory selection.
        /// </param>
        /// <param name="logger">
        ///     Engine logger used for diagnostics.
        /// </param>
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

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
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
