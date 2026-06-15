using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommandModule.VkCommandBufferSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommandModule.VkCommandPoolSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommandModule.VkCommandRecorderSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDeviceModule.VkContextSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDeviceModule.VkDeviceSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDeviceModule.VkSurfaceSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkPipelineModule.VkGraphicsPipelineSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResourceModule.VkSceneSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSwapchainModule.VkSwapchainManagerSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSynchronisationModule.VkSynchronizationSubModule;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkRenderModule.VkRendererResourcesSubModule
{
    /// <summary>
    /// Represents the complete Vulkan resource graph used by the renderer backend.
    ///
    /// The <see cref="VulkanRendererResources"/> class groups all major Vulkan
    /// systems that participate in rendering, including:
    /// - Vulkan context and instance management
    /// - Surface integration
    /// - Physical and logical device services
    /// - Swapchain management
    /// - Command recording infrastructure
    /// - Synchronization primitives
    ///
    /// This object serves as the ownership boundary for Vulkan runtime resources
    /// and simplifies resource management throughout the renderer backend.
    /// </summary>
    public sealed class VulkanRendererResources
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the Vulkan context containing the API entry point,
        /// instance, and debug infrastructure.
        /// </summary>
        public VulkanContext          VKContext          { get; }
        /// <summary>
        /// Gets the Vulkan presentation surface used for swapchain creation
        /// and platform window integration.
        /// </summary>
        public VulkanSurface          VKSurface          { get; }
        /// <summary>
        /// Gets the Vulkan device context containing the selected physical device,
        /// logical device, and queue information.
        /// </summary>
        public VulkanDeviceContext    VKDevice           { get; }

        /// <summary>
        /// Gets the swapchain manager responsible for presentation images,
        /// image views, framebuffers, and render pass resources.
        /// </summary>
        public VulkanSwapchainManager VKSwapchain        { get; }

        /// <summary>
        /// Gets the command pool used to allocate Vulkan command buffers.
        /// </summary>
        public VulkanCommandPool      VKCommandPool      { get; }
        /// <summary>
        /// Gets the primary command buffer used for rendering operations.
        /// </summary>
        public VulkanCommandBuffer    VKCommandBuffer    { get; }
        /// <summary>
        /// Gets the command recording service responsible for generating
        /// Vulkan rendering commands.
        /// </summary>
        public VulkanCommandRecorder  VKCommandRecorder  { get; }

        /// <summary>
        /// Gets the synchronization resources used to coordinate CPU and GPU
        /// frame execution.
        /// </summary>
        public VulkanSynchronization  VKSynchronization  { get; }

        /// <summary>
        /// Gets the Vulkan graphics pipeline containing the pipeline state
        /// and pipeline layout used for rendering.
        /// </summary>
        public VulkanGraphicsPipeline VKGraphicsPipeline { get; }

        /// <summary>
        /// Gets the active Vulkan scene containing renderable meshes
        /// and scene resources.
        /// </summary>
        public VulkanScene            VKScene            { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of
        /// <see cref="VulkanRendererResources"/> and stores references
        /// to all Vulkan systems required by the renderer.
        /// <para>
        /// This object acts as a centralized resource container,
        /// simplifying dependency management across renderer components.
        /// </para>
        /// </summary>
        /// <param name="vkContext">
        /// The Vulkan context containing the Vulkan API entry point,
        /// instance, and debug infrastructure.
        /// </param>
        /// <param name="vkSurface">
        /// The Vulkan surface used for presentation.
        /// </param>
        /// <param name="vkDevice">
        /// The Vulkan device context containing physical and logical device services.
        /// </param>
        /// <param name="vkSwapchain">
        /// The swapchain manager responsible for presentation resources.
        /// </param>
        /// <param name="vkCommandPool">
        /// The command pool used for command buffer allocation.
        /// </param>
        /// <param name="vkCommandBuffer">
        /// The primary command buffer wrapper used for rendering.
        /// </param>
        /// <param name="vkCommandRecorder">
        /// The command recording service responsible for Vulkan render commands.
        /// </param>
        /// <param name="vkSynchronization">
        /// The synchronization resources used for frame execution.
        /// </param>
        /// <param name="vkGraphicsPipeline">
        /// The graphics pipeline used for rendering.
        /// </param>
        /// <param name="vkScene">
        /// The active scene containing renderable resources.
        /// </param>
        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public VulkanRendererResources(
            VulkanContext          vkContext,
            VulkanSurface          vkSurface,
            VulkanDeviceContext    vkDevice,
            VulkanSwapchainManager vkSwapchain,
            VulkanCommandPool      vkCommandPool,
            VulkanCommandBuffer    vkCommandBuffer,
            VulkanCommandRecorder  vkCommandRecorder,
            VulkanSynchronization  vkSynchronization,
            VulkanGraphicsPipeline vkGraphicsPipeline,
            VulkanScene            vkScene
            )
        {
            VKContext          = vkContext;
            VKSurface          = vkSurface;
            VKDevice           = vkDevice;
            VKCommandPool      = vkCommandPool;
            VKSwapchain        = vkSwapchain;
            VKCommandBuffer    = vkCommandBuffer;
            VKCommandRecorder  = vkCommandRecorder;
            VKSynchronization  = vkSynchronization;
            VKGraphicsPipeline = vkGraphicsPipeline;
            VKScene            = vkScene;
        }

        // ════════════════════════════════════════════════════════════
        // ═══ Future:
        // ═══ DescriptorSetLayout
        // ═══ DescriptorPool
        // ═══ DescriptorSets
        // ═══ Texture resources
        // ═══ Uniform buffers
        // ═══ Material system
        // ════════════════════════════════════════════════════════════
    }
}
