namespace TKingEngine.Abstractions.Engine.Infrastructure.Graphics.API.Vulkan.Swapchain
{
    /// <summary>
    /// Implemented by GPU-backend managers that need to react to framebuffer size changes.
    /// The window layer calls only this interface — it never references Vulkan directly.
    /// </summary>
    public interface ISwapchainInvalidationHandler
    {
        /// <summary>
        /// Marks the swapchain as dirty with the new target size.
        /// The actual GPU recreation happens at a safe frame boundary, not inside this call.
        /// </summary>
        /// <param name="width">New framebuffer width in pixels.</param>
        /// <param name="height">New framebuffer height in pixels.</param>
        void OnSwapchainInvalidated(uint width, uint height);
    }
}
