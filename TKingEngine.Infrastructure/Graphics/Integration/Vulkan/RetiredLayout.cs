using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkPipeline;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkSynchronization;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan
{
    /// <summary>
    ///     Tracks a retired pipeline layout until its in-flight frames drain.
    /// </summary>
    internal sealed class RetiredLayout(VulkanPipelineLayout layout)
    {
        public VulkanPipelineLayout Layout { get; } = layout;
        public int FramesRemaining { get; set; } = VulkanSynchronization.MaxFramesInFlight;
    }
}