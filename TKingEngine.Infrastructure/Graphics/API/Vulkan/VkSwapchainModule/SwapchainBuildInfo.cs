using Silk.NET.Vulkan;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSwapchainModule.VkSwapchainSubModule;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSwapchainModule
{
    /// <summary>
    /// Immutable snapshot of all data required to build or rebuild a <see cref="VulkanSwapchain"/>.
    /// Passed by-value so the manager can safely capture it without holding GPU object references.
    /// </summary>
    public readonly struct SwapchainBuildInfo
    {
        public SurfaceCapabilitiesKHR Capabilities   { get; init; }
        public SurfaceFormatKHR[]     Formats        { get; init; }
        public PresentModeKHR[]       PresentModes   { get; init; }
        public SurfaceKHR             Surface        { get; init; }
        public SwapchainKHR           OldSwapchain   { get; init; }
        public uint                   FallbackWidth  { get; init; }
        public uint                   FallbackHeight { get; init; }
        public uint                   GraphicsFamily { get; init; }
        public uint                   PresentFamily  { get; init; }
    }
}
