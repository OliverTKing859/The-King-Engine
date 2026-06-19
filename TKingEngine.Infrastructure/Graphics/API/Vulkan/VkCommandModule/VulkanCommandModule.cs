using System;

using TKingEngine.Abstractions.Engine.Core.Modules;
using TKingEngine.Abstractions.Engine.Core.Modules.Context;
using TKingEngine.Abstractions.Engine.Core.Runtime.Cycle;
using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommandModule.VkCommandBufferSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommandModule.VkCommandPoolSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommandModule.VkCommandRecorderSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCoreModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDeviceModule;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommandModule
{
    /// <summary>
    ///     Vulkan command module responsible for the command pool,
    ///     command buffer, and command recorder.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Owned resources:
    ///         <list type="bullet">
    ///             <item><description>VkCommandPool</description></item>
    ///             <item><description>VkCommandBuffer (primary, one per frame-in-flight)</description></item>
    ///             <item><description>VulkanCommandRecorder (stateless recording helper)</description></item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         Dependencies: <see cref="VkCoreModule"/>, <see cref="VkDeviceModule"/>.
    ///     </para>
    ///
    ///     <para>
    ///         Registration order: 5 of 8.  Disposed fourth-to-last (order index 4).
    ///     </para>
    /// </remarks>
    internal sealed class VulkanCommandModule :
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
        private static readonly string      LogContext  = "CommandModule";

        // ═══ Owned: command pool + command buffer + recorder
        private VulkanCommandPool     vkCommandPool     = null!;
        private VulkanCommandBuffer   vkCommandBuffer   = null!;
        private VulkanCommandRecorder vkCommandRecorder = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name => "VkCommand";

        /// <summary>
        /// 
        /// </summary>
        public VulkanCommandPool     VkCommandPool     => vkCommandPool;
        /// <summary>
        /// 
        /// </summary>
        public VulkanCommandBuffer   VkCommandBuffer   => vkCommandBuffer;
        /// <summary>
        /// 
        /// </summary>
        public VulkanCommandRecorder VkCommandRecorder => vkCommandRecorder;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initialises the Vulkan command module.
        /// </summary>
        /// <param name="logger">Engine-wide logger.</param>
        public VulkanCommandModule(
            ILogger logger
            )
        {
            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "VkCommandModule constructed"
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
        ///     Resolves the device module, then allocates the command pool and buffer.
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

            var vkCore    = context.Get<VulkanCoreModule>();
            var vkDevice  = context.Get<VulkanDeviceModule>();

            vkCommandPool     = new VulkanCommandPool(
                vkCore.VkContext.Api,
                vkDevice.VkDevice.LogicalDevice,
                vkDevice.VkDevice.GraphicsFamily,
                logger
            );

            vkCommandBuffer   = new VulkanCommandBuffer(
                vkCore.VkContext.Api,
                vkDevice.VkDevice.LogicalDevice,
                vkCommandPool.Handle,
                logger
            );

            vkCommandRecorder = new VulkanCommandRecorder(
                vkCore.VkContext.Api,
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

            ArgumentNullException.ThrowIfNull(vkCommandPool,     nameof(vkCommandPool));
            ArgumentNullException.ThrowIfNull(vkCommandBuffer,   nameof(vkCommandBuffer));
            ArgumentNullException.ThrowIfNull(vkCommandRecorder, nameof(vkCommandRecorder));
            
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
        ///     Destroys the command buffer then the command pool.
        ///     The recorder holds no Vulkan handles and requires no disposal.
        /// </summary>
        public void Dispose()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Disposing started"
            );

            vkCommandBuffer?.Dispose();  // frees VkCommandBuffer
            vkCommandPool?.Dispose();    // destroys VkCommandPool

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose phase completed"
            );
        }
    }
}
