using TKingEngine.Infrastructure.Graphics.Vulkan.VKCommand.VKCommandBuffer;
using TKingEngine.Infrastructure.Graphics.Vulkan.VKCommand.VKCommandPool;
using TKingEngine.Infrastructure.Graphics.Vulkan.VKCommand.VKCommandRecorder;
using TKingEngine.Infrastructure.Graphics.Vulkan.VKContext;
using TKingEngine.Infrastructure.Graphics.Vulkan.VKDevice;
using TKingEngine.Infrastructure.Graphics.Vulkan.VKSurface;
using TKingEngine.Infrastructure.Graphics.Vulkan.VKSwapchain;
using TKingEngine.Infrastructure.Graphics.Vulkan.VKSynchronization;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.VKRenderer
{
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
            VulkanSynchronization  vkSynchronization
            )
        {
            VKContext         = vkContext;
            VKSurface         = vkSurface;
            VKDevice          = vkDevice;
            VKCommandPool     = vkCommandPool;
            VKSwapchain       = vkSwapchain;
            VKCommandBuffer   = vkCommandBuffer;
            VKCommandRecorder = vkCommandRecorder;
            VKSynchronization = vkSynchronization;
        }
    }
}
