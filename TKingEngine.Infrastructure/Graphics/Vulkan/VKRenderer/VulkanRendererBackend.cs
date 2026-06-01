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
        // ═══ Owned resources – disposed in reverse construction order
        private readonly VulkanContext          vkContext;
        private readonly VulkanSurface          vkSurface;
        private readonly VulkanDeviceContext    vkDeviceContext;
        private readonly VulkanCommandPool      vkCommandPool;
        private readonly VulkanSwapchainManager vkSwapchainManager;
        private readonly VulkanCommandBuffer    vkCommandBuffer;
        private readonly VulkanCommandRecorder  vkCommandRecorder;
        private readonly VulkanSynchronization  vkSynchronization;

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
            VulkanContext          vkContext,
            VulkanSurface          vkSurface,
            VulkanDeviceContext    vkDeviceContext,
            VulkanCommandPool      vkCommandPool,
            VulkanSwapchainManager vkSwapchainManager,
            VulkanCommandBuffer    vkCommandBuffer,
            VulkanCommandRecorder  vkCommandRecorder,
            VulkanSynchronization  vkSynchronization,
            VulkanRenderer         vkRenderer,
            ILogger                logger
            )
        {
            this.vkContext          = vkContext;
            this.vkSurface          = vkSurface;
            this.vkDeviceContext    = vkDeviceContext;
            this.vkCommandPool      = vkCommandPool;
            this.vkSwapchainManager = vkSwapchainManager;
            this.vkCommandBuffer    = vkCommandBuffer;
            this.vkCommandRecorder  = vkCommandRecorder;
            this.vkSynchronization  = vkSynchronization;
            this.vkRenderer         = vkRenderer;
            this.logger             = logger;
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
        public void RenderFrame()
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

            vkSynchronization.Dispose();
            vkCommandBuffer.Dispose();
            vkCommandPool.Dispose();
            vkSwapchainManager.Dispose();
            vkDeviceContext.Dispose();
            vkSurface.Dispose();

            // VulkanContext (Instance + DebugMessenger) zuletzt
            // TODO: VulkanContext.Dispose() implementieren wenn VulkanDebugMessenger / VulkanInstance IDisposable erhalten
        }
    }
}
