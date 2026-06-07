using System;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Handle;
using TKingEngine.Infrastructure.Graphics.Vulkan.Command.CommandBuffer;
using TKingEngine.Infrastructure.Graphics.Vulkan.Command.CommandPool;
using TKingEngine.Infrastructure.Graphics.Vulkan.Command.CommandRecorder;
using TKingEngine.Infrastructure.Graphics.Vulkan.Core.Context;
using TKingEngine.Infrastructure.Graphics.Vulkan.Core.Surface;
using TKingEngine.Infrastructure.Graphics.Vulkan.DeviceServices;
using TKingEngine.Infrastructure.Graphics.Vulkan.Pipelines;
using TKingEngine.Infrastructure.Graphics.Vulkan.Rendering.Renderer;
using TKingEngine.Infrastructure.Graphics.Vulkan.Rendering.RendererResources;
using TKingEngine.Infrastructure.Graphics.Vulkan.Resources.Shader;
using TKingEngine.Infrastructure.Graphics.Vulkan.Resources.Synchronization;
using TKingEngine.Infrastructure.Graphics.Vulkan.Scene;
using TKingEngine.Infrastructure.Graphics.Vulkan.Swapchain;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Rendering.Backend
{
    /// <summary>
    /// Factory responsible for building the Vulkan rendering backend.
    ///
    /// The <see cref="VulkanRendererBackendFactory"/> creates and wires together
    /// all Vulkan-specific engine systems required for rendering, including:
    /// - Vulkan context initialization
    /// - Surface creation
    /// - Physical and logical device selection
    /// - Swapchain management
    /// - Command infrastructure
    /// - Synchronization resources
    /// - Frame rendering systems
    ///
    /// This class serves as the composition root for the Vulkan graphics stack
    /// and produces a fully initialized <see cref="IRendererBackend"/> instance
    /// ready for engine use.
    /// </summary>
    public class VulkanRendererBackendFactory : IRendererBackendFactory
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 
        private readonly System.Func<
            Abstractions.Engine.Core.Event.IEventBus> eventBusProvider;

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
            System.Func<Abstractions.Engine.Core.Event.IEventBus> eventBusProvider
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

            // ═══ 4. Vulkan Scene
            var vkScene = new VulkanScene(
                vkContext.Api,
                vkDevice.LogicalDevice,
                vkDevice.PhysicalDevice
            );


            // ═══ 5. Swapchain manager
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

            var vertexShader = new VulkanShaderModule(
                vkContext.Api,
                vkDevice.LogicalDevice,
                "Graphics/Vulkan/Assets/Shaders/Triangle/triangle.vert.spv"
            );

            var fragmentShader = new VulkanShaderModule(
                vkContext.Api,
                vkDevice.LogicalDevice,
                "Graphics/Vulkan/Assets/Shaders/Triangle/triangle.frag.spv"
            );

            if (vkSwapchain.RenderPass is null)
            {
                throw new InvalidOperationException(
                    "RenderPass was not created."
                );
            }

            var vkGraphicsPipeline = new VulkanGraphicsPipeline(
                vkContext.Api,
                vkDevice.LogicalDevice,
                vkSwapchain.RenderPass.Handle,
                vertexShader.Handle,
                fragmentShader.Handle
            );

            vertexShader.Dispose();
            fragmentShader.Dispose();

            // ═══ 6. Command pool + buffer + recorder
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

            // ═══ 7. Synchronization primitives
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
                vkSynchronization,
                vkGraphicsPipeline,
                vkScene
            );

            // ═══ 8. Frame-loop renderer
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
                vkGraphicsPipeline,
                vkScene,
                logger
            );

            // ═══ 9. Assemble backend (owns all resources above)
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
