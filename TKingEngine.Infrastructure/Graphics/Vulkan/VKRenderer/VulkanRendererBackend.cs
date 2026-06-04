using TKingEngine.Abstractions.Engine.Core.Frame;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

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
    /// <summary>
    /// Vulkan implementation of <see cref="IRendererBackend"/>.
    /// Owns the complete Vulkan resource stack and delegates frame rendering to
    /// <see cref="VulkanRenderer"/>. No Vulkan types are visible to callers.
    /// </summary>
    public sealed unsafe class VulkanRendererBackend : IRendererBackend
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Owned resources
        private readonly VulkanRendererResources vkResources;

        // ═══ Frame-loop orchestrator (does not own any resources)
        private readonly VulkanRenderer vkRenderer;

        // ═══ Engine logger
        private readonly ILogger logger;
        // ═══ Logging category tag used on every logger call from this class
        private const string LogCategory = "VULKAN:RendererBackend";

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Accepts all pre-built Vulkan subsystems.
        /// Use <see cref="VulkanRendererBackendFactory"/> to construct this.
        /// </summary>
        /// <param name="vkContext"></param>
        /// <param name="vkSurface"></param>
        /// <param name="vkSwapchainManager"></param>
        /// <param name="vkCommandBuffer"></param>
        /// <param name="vkCommandRecorder"></param>
        /// <param name="vkSynchronization"></param>
        /// <param name="vkRenderer"></param>
        /// <param name="logger"></param>
        public VulkanRendererBackend(
            VulkanRendererResources vkResources,
            VulkanRenderer          vkRenderer,
            ILogger                 logger
            )
        {
            this.vkResources = vkResources;
            this.vkRenderer  = vkRenderer;
            this.logger      = logger;
        }


        // ════════════════════════════════════════════════════════════
        // INITIALIZE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Initialize()
        {
            logger.Info(
                LogCategory,
                "VulkanRendererBackend initialized."
            );
        }

        // ════════════════════════════════════════════════════════════
        // RENDERFRAME
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        /// The <paramref name="frameContext"/> carries engine-level frame data
        /// (FrameId, DeltaTime). Vulkan-internal frame state (swapchain image
        /// index, semaphores, fences) is managed entirely by
        /// <see cref="VulkanRenderer"/> and is not exposed here.
        /// </remarks>
        public void RenderFrame(FrameContext frameContext)
        {
            logger.Debug("VULKAN", "RenderFrame");

            vkRenderer.RenderFrame();
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE (reverse construction order)
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            logger.Info(
                LogCategory,
                "VulkanRendererBackend disposing…"
            );

            vkResources.VKSynchronization.Dispose();
            vkResources.VKCommandBuffer.Dispose();
            vkResources.VKCommandPool.Dispose();
            vkResources.VKSwapchain.Dispose();
            vkResources.VKDevice.Dispose();
            vkResources.VKSurface.Dispose();

            // VulkanContext (Instance + DebugMessenger) zuletzt
            // TODO: VulkanContext.Dispose() implementieren wenn VulkanDebugMessenger / VulkanInstance IDisposable erhalten
        }
    }
}
