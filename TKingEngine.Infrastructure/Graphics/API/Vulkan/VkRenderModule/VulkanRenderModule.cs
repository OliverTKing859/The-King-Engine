using Silk.NET.OpenAL;
using Silk.NET.Vulkan.Extensions.KHR;

using System;

using TKingEngine.Abstractions.Engine.Core.Modules;
using TKingEngine.Abstractions.Engine.Core.Modules.Context;
using TKingEngine.Abstractions.Engine.Core.Runtime.Cycle;
using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommandModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCoreModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDeviceModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkPipelineModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkRenderModule.VkRendererSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResourceModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSwapchainModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSynchronisationModule;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkRenderModule
{
    /// <summary>
    ///     Vulkan render module responsible for the per-frame render execution system.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="VulkanRenderModule"/> is the terminal node of the Vulkan module graph.
    ///         It holds a reference to <c>VulkanRenderer</c>, which orchestrates the
    ///         <c>Acquire → Record → Submit → Present</c> frame loop.
    ///     </para>
    ///
    ///     <para>
    ///         <see cref="VulkanRenderModule"/> does NOT own any GPU resource handles.
    ///         All resources it uses are resolved from sibling modules during the wire phase.
    ///         This mirrors the existing <c>VulkanRenderer</c> design contract.
    ///     </para>
    ///
    ///     <para>
    ///         Dependencies: all preceding Vulkan modules.
    ///     </para>
    ///
    ///     <para>
    ///         Registration order: 8 of 8.  Disposed first (order index 7).
    ///     </para>
    /// </remarks>
    internal sealed class VulkanRenderModule :
        IModule,
        IBuildableModule,
        IWireableModule,
        IValidatableModule,
        IActivateableModule,
        IRuntimeModule,
        IDisposableModule
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "RenderModule";

        // ═══ Render execution system (does not own Vulkan handles)
        private VulkanRenderer vkRenderer = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name => "VkRender";

        public VulkanRenderer VkRenderer => vkRenderer;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initialises the Vulkan render module.
        /// </summary>
        /// <param name="logger">Engine-wide logger.</param>
        public VulkanRenderModule(
            ILogger logger
            )
        {
            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "VkRenderModule constructed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Build()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Build phase started"
            );

            // ═══ Renderer construction deferred to Wire() where all dependencies are resolved.

            logger.Info(
                LogCategory,
                LogContext,
                "Build phase completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Resolves all upstream module dependencies and constructs
        ///     the <c>VulkanRenderer</c> frame execution system.
        /// </summary>
        public void Wire(
            IModuleContext context
            )
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Wire phase started"
            );

            var vkCore            = context.Get<VulkanCoreModule>();
            var vkDevice          = context.Get<VulkanDeviceModule>();
            var vkSwapchain       = context.Get<VulkanSwapchainModule>();
            var vkPipeline        = context.Get<VulkanPipelineModule>();
            var vkCommand         = context.Get<VulkanCommandModule>();
            var vkSynchronisation = context.Get<VulkanSynchronizationModule>();
            var vkResource        = context.Get<VulkanResourceModule>();

            if (!vkCore.VkContext.Api.TryGetDeviceExtension(
                vkCore.VkContext.Instance.Handle,
                vkDevice.VkDevice.LogicalDevice,
                out KhrSwapchain khrSwapchain
                ))
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    "VK_KHR_swapchain device extension is not available."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} VK_KHR_swapchain device extension is not available."
                );
            }

            vkRenderer = new VulkanRenderer(
                vkCore.VkContext.Api,
                vkDevice.VkDevice.LogicalDevice,
                vkDevice.VkDevice.GraphicsQueue,
                vkDevice.VkDevice.PresentQueue,
                khrSwapchain,
                vkSwapchain.VkSwapchain,
                vkCommand.VkCommandBuffer,
                vkCommand.VkCommandRecorder,
                vkSynchronisation.VkSynchronization,
                vkPipeline.VkGraphicsPipeline,
                vkResource.VkScene,
                logger
            );

            logger.Debug(
                LogCategory,
                LogContext,
                "Wire phase completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Validate()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Validate phase started"
            );

            ArgumentNullException.ThrowIfNull(vkRenderer, nameof(vkRenderer));
            
            logger.Info(
                LogCategory,
                LogContext,
                "Validate phase completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Places the renderer into its runtime-ready state.
        /// </summary>
        public void Activate()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Activate phase started"
            );

            vkRenderer.RenderFrame();

            logger.Info(
                LogCategory,
                LogContext,
                "Activate phase completed — renderer ready"
            );
        }

        // ════════════════════════════════════════════════════════════
        // RUNTIME
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// 
        /// </summary>
        public void Runtime(
            IRuntimeRegistry registry
            )
        {
            // ???
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Disposes the render execution system.
        ///     This module is disposed FIRST because it is the last to be registered.
        /// </summary>
        /// <remarks>
        ///     GPU idle must be asserted by the caller before invoking <see cref="Dispose"/>.
        ///     Typically achieved via <c>vkDeviceWaitIdle</c> inside <see cref="VkDeviceModule"/>.
        /// </remarks>
        public void Dispose()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Disposing started"
            );

            // VulkanRenderer does not own Vulkan handles — no-op disposal.
            // Resources are owned by sibling modules and disposed after this.

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose phase completed"
            );
        }
    }
}
