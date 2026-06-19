using System;

using TKingEngine.Abstractions.Engine.Core.Modules;
using TKingEngine.Abstractions.Engine.Core.Modules.Context;
using TKingEngine.Abstractions.Engine.Core.Runtime.Cycle;
using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCoreModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDeviceModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSynchronisationModule.VkSynchronizationSubModule;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSynchronisationModule
{
    /// <summary>
    ///     Vulkan synchronisation module responsible for GPU-CPU and GPU-GPU
    ///     synchronisation primitives.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Owned resources:
    ///         <list type="bullet">
    ///             <item><description>Image-available semaphore (VkSemaphore)</description></item>
    ///             <item><description>Render-finished semaphore (VkSemaphore)</description></item>
    ///             <item><description>In-flight fence (VkFence)</description></item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         Dependencies: <see cref="VkCoreModule"/>, <see cref="VkDeviceModule"/>.
    ///     </para>
    ///
    ///     <para>
    ///         Registration order: 6 of 8.  Disposed third-to-last (order index 5).
    ///     </para>
    /// </remarks>
    public class VulkanSynchronizationModule :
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
        private static readonly string      LogContext  = "SynchronizationModule";

        // ═══ Owned: semaphores and in-flight fence
        private VulkanSynchronization vkSynchronization = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name => "VkSynchronization";

        /// <summary>
        /// 
        /// </summary>
        public VulkanSynchronization VkSynchronization => vkSynchronization;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initialises the Vulkan synchronisation module.
        /// </summary>
        /// <param name="logger">Engine-wide logger.</param>
        public VulkanSynchronizationModule(
            ILogger logger
            )
        {
            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "VkSyncModule constructed"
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
        ///     Resolves the device module and creates semaphores and fences.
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

            vkSynchronization = new VulkanSynchronization(
                vkCore.VkContext.Api,
                vkDevice.VkDevice.LogicalDevice,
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

            ArgumentNullException.ThrowIfNull(vkSynchronization, nameof(vkSynchronization));
            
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
        ///     Destroys semaphores and the in-flight fence.
        /// </summary>
        public void Dispose()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Disposing started"
            );

            vkSynchronization?.Dispose();  // destroys Semaphores (image-available, render-finished) + Fence

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose phase completed"
            );
        }
    }
}
