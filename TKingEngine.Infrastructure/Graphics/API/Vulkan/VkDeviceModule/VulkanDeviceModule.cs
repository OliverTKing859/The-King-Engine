using TKingEngine.Abstractions.Engine.Core.Modules;
using TKingEngine.Abstractions.Engine.Core.Modules.Context;
using TKingEngine.Abstractions.Engine.Core.Runtime.Cycle;
using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDeviceModule
{
    /// <summary>
    ///     Vulkan device module responsible for the platform surface,
    ///     physical device selection, logical device, and queue handles.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Owned resources:
    ///         <list type="bullet">
    ///             <item><description>VkSurfaceKHR (platform window surface)</description></item>
    ///             <item><description>VkPhysicalDevice (selected GPU adapter)</description></item>
    ///             <item><description>VkDevice (logical device)</description></item>
    ///             <item><description>Graphics queue and present queue handles</description></item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         Dependencies: <see cref="VkCoreModule"/> (VkInstance, API entry point).
    ///     </para>
    ///
    ///     <para>
    ///         Registration order: 2 of 8.  Disposed second-to-last (order index 1).
    ///     </para>
    /// </remarks>
    internal sealed class VulkanDeviceModule :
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
        private static readonly string      LogContext  = "DeviceModule";

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name => "VkDevice";

        // TODO: public VulkanSurface       VkSurface => vkSurface;
        // TODO: public VulkanDeviceContext VkDevice  => vkDevice;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initialises the Vulkan device module.
        /// </summary>
        /// <param name="logger">Engine-wide logger.</param>
        public VulkanDeviceModule(
            ILogger logger
            )
        {
            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "VkDeviceModule constructed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates a stub device module.
        ///     Full implementation requires the wired <see cref="VkCoreModule"/> context.
        /// </summary>
        public void Build()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Build phase started"
            );

            // TODO: Actual resource creation occurs after Wire() resolves vkCore.
            //       Construction order: VulkanSurface → VulkanDeviceContext (PhysDevice + LogicalDevice + Queues)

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
        ///     Resolves the <see cref="VkCoreModule"/> dependency and creates
        ///     the surface, physical device, logical device, and queues.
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

            // TODO: vkCore = context.Get<VkCoreModule>();
            // TODO: vkSurface = new VulkanSurface(vkCore.VkContext.Api, vkCore.VkContext.Instance.Handle, nativeWindowHandle, logger);
            // TODO: vkDevice  = new VulkanDeviceContext(vkCore.VkContext.Api, vkCore.VkContext.Instance.Handle, vkSurface.Handle, logger);

            logger.Debug(
                LogCategory,
                LogContext,
                "Wire phase completed"
            );
        }

        // ════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Validates that the surface and device were successfully created.
        /// </summary>
        public void Validate()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Validate phase started"
            );

            // TODO: ArgumentNullException.ThrowIfNull(vkSurface, nameof(vkSurface));
            // TODO: ArgumentNullException.ThrowIfNull(vkDevice,  nameof(vkDevice));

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
        ///     Activates the device module.
        ///     <see cref="VulkanDeviceModule"/> requires no deferred activation.
        /// </summary>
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
        ///     Destroys the logical device then the surface.
        /// </summary>
        /// <remarks>
        ///     The logical device must be destroyed before the surface,
        ///     and the surface must be destroyed before the instance (owned by VkCoreModule).
        /// </remarks>
        public void Dispose()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Disposing started"
            );

            // TODO: vkDevice.Dispose();   // destroys LogicalDevice (VkDevice)
            // TODO: vkSurface.Dispose();  // destroys VkSurfaceKHR

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose phase completed"
            );
        }

    }
}
