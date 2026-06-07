using TKingEngine.Infrastructure.Graphics.Vulkan.Core.Surface;
using TKingEngine.Infrastructure.Graphics.Vulkan.Resources.Synchronization;
using TKingEngine.Infrastructure.Graphics.Vulkan.Swapchain;
using TKingEngine.Infrastructure.Graphics.Vulkan.Command.CommandBuffer;
using TKingEngine.Infrastructure.Graphics.Vulkan.Command.CommandPool;
using TKingEngine.Infrastructure.Graphics.Vulkan.Command.CommandRecorder;
using TKingEngine.Infrastructure.Graphics.Vulkan.Core.Context;
using TKingEngine.Infrastructure.Graphics.Vulkan.DeviceServices;
using TKingEngine.Infrastructure.Graphics.Vulkan.Pipelines;
using TKingEngine.Infrastructure.Graphics.Vulkan.Resources.Buffers.VertexBuffer;
using TKingEngine.Infrastructure.Graphics.Vulkan.Scene;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Rendering.RendererResources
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
        public VulkanContext          VKContext { get; }
        public VulkanSurface          VKSurface { get; }
        public VulkanDeviceContext    VKDevice { get; }
        public VulkanSwapchainManager VKSwapchain { get; }
        public VulkanCommandPool      VKCommandPool { get; }
        public VulkanCommandBuffer    VKCommandBuffer { get; }
        public VulkanCommandRecorder  VKCommandRecorder { get; }
        public VulkanSynchronization  VKSynchronization { get; }
        public VulkanGraphicsPipeline VKGraphicsPipeline { get; }
        public VulkanScene VKScene { get; }


        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="VulkanRendererResources"/> class.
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
    }
}
