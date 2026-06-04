using TKingEngine.Abstractions.Engine.Infrastructure.Graphics;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Handle;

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
    public class VulkanRendererBackendFactory : IRendererBackendFactory
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 
        private readonly System.Func<
            TKingEngine.Abstractions.Engine.Core.Event.IEventBus> eventBusProvider;

        // ════════════════════════════════════════════════════════════
        // CONSTANTS
        // ════════════════════════════════════════════════════════════
        // ═══ Logging category tag used on every logger call from this class
        private const string LogCategory = "VULKAN:Factory";

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes the factory with engine-wide services that the Vulkan stack requires.
        /// </summary>
        /// <param name="eventBusProvider">
        /// Provides the engine event bus (required by <c>VulkanSwapchainManager</c>
        /// for resize event handling). Passed as a delegate to avoid construction-time dependency cycles.
        /// </param>
        public VulkanRendererBackendFactory(
            System.Func<TKingEngine.Abstractions.Engine.Core.Event.IEventBus> eventBusProvider
            )
        {
            this.eventBusProvider = eventBusProvider;
        }

        // ════════════════════════════════════════════════════════════
        // IRendererBackendFactory
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IRendererBackend Create(
            RendererConfig config,
            INativeWindowHandle nativeWindowHandle,
            ILogger logger
            )
        {
            logger.Info(LogCategory,
                "Building Vulkan renderer backend…"
            );

            // ═══ 1. Core Vulkan context (VkInstance + debug messenger)
            var vkContext = new VulkanContext(logger);

            // ═══ 2. Platform surface (VkSurfaceKHR from native window handle)
            var vkSurface = new VulkanSurface(
                vkContext.Api,
                vkContext.Instance.Handle,
                nativeWindowHandle,
                logger
            );

            // ═══ 3. Device context (PhysicalDevice + LogicalDevice + Queues)
            var vkDevice = new VulkanDeviceContext(
                vkContext.Api,
                vkContext.Instance.Handle,
                vkSurface.Handle,
                logger
            );

            // ═══ 4. Swapchain manager
            var initialSize = new System.Drawing.Size(1920, 1080);  // TODO: read from RendererConfig
            var vkSwapchain = new VulkanSwapchainManager(
                vkContext.Api,
                vkContext.Instance.Handle,
                vkDevice.PhysicalDevice,
                vkDevice.LogicalDevice,
                vkSurface.Handle,
                vkDevice.GraphicsFamily,
                vkDevice.PresentFamily,
                eventBusProvider(),
                logger,
                (uint)initialSize.Width,
                (uint)initialSize.Height
            );

            // ═══ 5. Command pool + buffer + recorder
            var vkCommandPool = new VulkanCommandPool(
                vkContext.Api,
                vkDevice.LogicalDevice,
                vkDevice.GraphicsFamily,
                logger
            );

            var vkCommandBuffer = new VulkanCommandBuffer(
                vkContext.Api,
                vkDevice.LogicalDevice,
                vkCommandPool.Handle,
                logger
            );

            var vkCommandRecorder = new VulkanCommandRecorder(
                vkContext.Api,
                logger
            );

            // ═══ 6. Synchronization primitives
            var vkSynchronization = new VulkanSynchronization(
                vkContext.Api,
                vkDevice.LogicalDevice,
                logger
            );

            var vkResources = new VulkanRendererResources(
                vkContext,
                vkSurface,
                vkDevice,
                vkSwapchain,
                vkCommandPool,
                vkCommandBuffer,
                vkCommandRecorder,
                vkSynchronization
            );

            // ═══ 7. Frame-loop renderer
            if (!vkContext.Api.TryGetDeviceExtension(
                vkContext.Instance.Handle,
                vkDevice.LogicalDevice,
                out Silk.NET.Vulkan.Extensions.KHR.KhrSwapchain khrSwapchain))
            {
                throw new System.InvalidOperationException(
                    "[VulkanRendererBackendFactory] VK_KHR_swapchain not available."
                );
            }

            var vkRenderer = new VulkanRenderer(
                vkContext.Api,
                vkDevice.LogicalDevice,
                vkDevice.GraphicsQueue,
                vkDevice.PresentQueue,
                khrSwapchain,
                vkSwapchain,
                vkCommandBuffer,
                vkCommandRecorder,
                vkSynchronization,
                logger
            );

            // ═══ 8. Assemble backend (owns all resources above)
            var backend = new VulkanRendererBackend(
                vkResources,
                vkRenderer,
                logger
            );

            logger.Info(
                LogCategory,
                "Vulkan renderer backend ready."
            );

            return backend;
        }
    }
}
