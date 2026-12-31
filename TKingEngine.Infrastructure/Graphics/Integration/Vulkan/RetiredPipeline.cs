using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkPipeline.VkGraphicsPipeline;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkSynchronization;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan
{
    /// <summary>
    ///     Tracks a retired graphics pipeline until its in-flight frames drain.
    /// </summary>
    internal sealed class RetiredPipeline(VulkanGraphicsPipeline pipeline)
    {
        public VulkanGraphicsPipeline Pipeline { get; } = pipeline;
        public int FramesRemaining { get; set; } = VulkanSynchronization.MaxFramesInFlight;
    }
}