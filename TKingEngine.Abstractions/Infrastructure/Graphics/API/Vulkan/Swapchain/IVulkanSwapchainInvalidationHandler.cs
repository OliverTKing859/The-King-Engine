namespace TKingEngine.Abstractions.Infrastructure.Graphics.API.Vulkan.Swapchain
{
    /// <summary>
    ///     🤝 Defines the contract for components that defer Vulkan swapchain recreation after framebuffer size changes.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This interface serves as an abstraction boundary between the windowing layer and the GPU backend.
    ///         It ensures that windowing components can trigger swapchain invalidations without holding a direct dependency
    ///         on Vulkan implementation details.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="TKingEngine.Abstractions.Module.Window.Event.WindowResizedEvent"/>
    ///     </para>
    /// </remarks>
    public interface IVulkanSwapchainInvalidationHandler
    {
        /// <summary>
        ///     ⛓️ Records a pending framebuffer size change and marks the swapchain for deferred recreation.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This method MUST NOT execute immediate GPU resource allocation or destruction.
        ///         Instead, it records the pending target size so that swapchain recreation can occur safely
        ///         at a valid frame boundary on the main render pipeline.
        ///     </para>
        /// </remarks>
        /// <param name="width">📋 <i>New target framebuffer width in pixels.</i></param>
        /// <param name="height">📋 <i>New target framebuffer height in pixels.</i></param>
        void OnSwapchainInvalidated(uint width, uint height);
    }
}
