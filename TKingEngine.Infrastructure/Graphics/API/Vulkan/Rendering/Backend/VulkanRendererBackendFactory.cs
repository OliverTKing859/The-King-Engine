using Silk.NET.Vulkan.Extensions.KHR;

using System;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommandModule.VkCommandBufferSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommandModule.VkCommandPoolSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommandModule.VkCommandRecorderSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDeviceModule.VkDeviceSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDeviceModule.VkSurfaceSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDeviceModule.VkContextSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkRenderModule.VkRendererResourcesSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkRenderModule.VkRendererSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkPipelineModule.VkGraphicsPipelineSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkPipelineModule.VkShaderSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSwapchainModule.VkSwapchainManagerSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSynchronisationModule.VkSynchronizationSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResourceModule.VkSceneSubModule;

using TKingEngine.Abstractions.Engine.Core.Event;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Handle;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend.Config;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.Rendering.Backend
{
    /// <summary>
    ///     Factory responsible for assembling the complete Vulkan rendering backend.
    /// </summary>
    /// <remarks>
    ///     This class is the composition root of the Vulkan renderer stack.
    ///     It is responsible for creating and wiring all subsystems:
    ///
    ///     - Vulkan instance/context
    ///     - Surface abstraction
    ///     - Physical + logical device selection
    ///     - Swapchain + render pass lifecycle
    ///     - Shader modules
    ///     - Graphics pipeline
    ///     - Command infrastructure
    ///     - Synchronization primitives
    ///     - Frame renderer
    ///
    ///     ⚠ IMPORTANT ARCHITECTURAL NOTE:
    ///     This factory is already approaching “God Object” territory.
    ///     If additional systems are added (descriptor sets, textures, materials),
    ///     this class MUST be split into:
    ///
    ///     - VulkanDeviceBuilder
    ///     - VulkanPipelineBuilder
    ///     - VulkanRenderGraphBuilder
    ///     - VulkanFrameSystemBuilder
    ///
    ///     Otherwise initialization complexity will become unmaintainable.
    /// </remarks>
    public class VulkanRendererBackendFactory : IRendererBackendFactory
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "BackendFactory";

        // ═══ 
        private readonly Func<
            IEventBus> eventBusProvider;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes the factory with engine-wide services that the Vulkan stack requires.
        /// </summary>
        /// <param name="eventBusProvider">
        ///     Provides the engine event bus (required by <c>VulkanSwapchainManager</c>
        ///     for resize event handling). Passed as a delegate to avoid construction-time dependency cycles.
        /// </param>
        public VulkanRendererBackendFactory(
            Func<IEventBus> eventBusProvider,
            ILogger                                        logger
            )
        {
            this.eventBusProvider = eventBusProvider;
            this.logger           = logger;
        }

        // ════════════════════════════════════════════════════════════
        // IRendererBackendFactory
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Builds a fully initialized Vulkan rendering backend.
        /// </summary>
        /// <remarks>
        ///     This method wires together all Vulkan subsystems in strict dependency order:
        ///
        ///     1. Vulkan instance + debug layer
        ///     2. Window surface
        ///     3. Physical + logical device selection
        ///     4. Swapchain + render pass creation
        ///     5. Scene + GPU resources
        ///     6. Shader modules (temporary, discarded after pipeline creation)
        ///     7. Graphics pipeline
        ///     8. Command system (pool, buffer, recorder)
        ///     9. Synchronization primitives
        ///     10. Frame renderer
        ///
        ///     ⚠ WARNING:
        ///     This method currently performs full engine bootstrapping logic.
        ///     It is not suitable for runtime recreation (e.g. device loss recovery).
        /// 
        ///     ⚠ WARNING:
        ///     Shader modules are temporary build resources.
        ///     They are destroyed immediately after pipeline creation.
        /// </remarks>
        public IRendererBackend Create(
            RendererConfig config,
            INativeWindowHandle nativeWindowHandle
            )
        {
            logger.Info(
                LogCategory,
                LogContext,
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
                vkDevice.PhysicalDevice,
                logger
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
                "Graphics/API/Vulkan/Assets/Shaders/Triangle/triangle.vert.spv",
                logger
            );

            var fragmentShader = new VulkanShaderModule(
                vkContext.Api,
                vkDevice.LogicalDevice,
                "Graphics/API/Vulkan/Assets/Shaders/Triangle/triangle.frag.spv",
                logger
            );

            if (vkSwapchain.Swapchain.RenderPass is null)
            {
                throw new InvalidOperationException(
                    "RenderPass was not created."
                );
            }

            var vkGraphicsPipeline = new VulkanGraphicsPipeline(
                vkContext.Api,
                vkDevice.LogicalDevice,
                vkSwapchain.Swapchain.RenderPass.Handle,
                vertexShader.Handle,
                fragmentShader.Handle,
                logger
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
                out KhrSwapchain khrSwapchain))
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "VK_KHR_swapchain not available."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} VK_KHR_swapchain not available."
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
                LogContext,
                "Vulkan renderer backend ready."
            );

            return backend;
        }
    }
}
