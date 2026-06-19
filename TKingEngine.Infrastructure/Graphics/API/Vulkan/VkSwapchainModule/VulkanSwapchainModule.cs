using System;

using TKingEngine.Abstractions.Engine.Core.Event;
using TKingEngine.Abstractions.Engine.Core.Modules;
using TKingEngine.Abstractions.Engine.Core.Modules.Context;
using TKingEngine.Abstractions.Engine.Core.Runtime.Cycle;
using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCoreModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDeviceModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSwapchainModule.VkSwapchainManagerSubModule;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSwapchainModule
{
    /// <summary>
    ///     Vulkan swapchain module responsible for the swapchain,
    ///     image views, and framebuffers.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Owned resources:
    ///         <list type="bullet">
    ///             <item><description>VkSwapchainKHR</description></item>
    ///             <item><description>VkImageView array (one per swapchain image)</description></item>
    ///             <item><description>VkFramebuffer array (one per swapchain image)</description></item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         Dependencies: <see cref="VkCoreModule"/>, <see cref="VkDeviceModule"/>.
    ///     </para>
    ///
    ///     <para>
    ///         Registration order: 3 of 8.  Disposed third-to-last (order index 2).
    ///     </para>
    /// </remarks>
    internal sealed class VulkanSwapchainModule :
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
        private readonly ILogger logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string LogContext = "SwapchainModule";

        private readonly IEventBus eventBus;
        private readonly uint      initialWidth;
        private readonly uint      initialHeight;

        private VulkanSwapchainManager vkSwapchain = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name => throw new System.NotImplementedException();

        public VulkanSwapchainManager VkSwapchain => vkSwapchain;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initialises the Vulkan swapchain module.
        /// </summary>
        /// <param name="logger">Engine-wide logger.</param>
        public VulkanSwapchainModule(
            ILogger   logger,
            IEventBus eventBus,
            uint      initialWidth,
            uint      initialHeight
            )
        {
            this.logger        = logger;
            this.eventBus      = eventBus;
            this.initialWidth  = initialWidth;
            this.initialHeight = initialHeight;

            logger.Debug(
                LogCategory,
                LogContext,
                "VkSwapchainModule constructed"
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

            // ═══ Resource creation deferred to Wire() where device context is available.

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
        ///     Resolves device and core modules, then creates the swapchain
        ///     with image views and framebuffers.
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

            var vkCore   = context.Get<VulkanCoreModule>();

            var vkDevice = context.Get<VulkanDeviceModule>();

            vkSwapchain  = new VulkanSwapchainManager(
                vkCore.VkContext.Api,
                vkCore.VkContext.Instance.Handle,
                vkDevice.VkDevice.PhysicalDevice,
                vkDevice.VkDevice.LogicalDevice,
                vkDevice.VkSurface.Handle,
                vkDevice.VkDevice.GraphicsFamily,
                vkDevice.VkDevice.PresentFamily,
                eventBus,
                logger,
                initialWidth,
                initialHeight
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

            ArgumentNullException.ThrowIfNull(vkSwapchain, nameof(vkSwapchain));
            
            logger.Info(
                LogCategory,
                LogContext,
                "Validate phase completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Activate()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Activate phase skipped (no deferred activation)"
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
        ///     Destroys framebuffers, image views, and the swapchain.
        /// </summary>
        public void Dispose()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Disposing started"
            );

            vkSwapchain?.Dispose();  // ═══ destroys Framebuffers → ImageViews → VkSwapchainKHR

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose phase completed"
            );
        }
    }
}
