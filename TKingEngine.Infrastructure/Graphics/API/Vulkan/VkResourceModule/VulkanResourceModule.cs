using TKingEngine.Abstractions.Engine.Core.Modules;
using TKingEngine.Abstractions.Engine.Core.Modules.Context;
using TKingEngine.Abstractions.Engine.Core.Runtime.Cycle;
using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResourceModule
{
    /// <summary>
    ///     Vulkan resource module responsible for GPU buffers, images,
    ///     and scene mesh resources.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Owned resources:
    ///         <list type="bullet">
    ///             <item><description>Vertex buffers (VkBuffer + VkDeviceMemory)</description></item>
    ///             <item><description>Index buffers (VkBuffer + VkDeviceMemory)</description></item>
    ///             <item><description>Staging buffers (transient)</description></item>
    ///             <item><description>Scene images and GPU mesh data</description></item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         Dependencies: <see cref="VkCoreModule"/>, <see cref="VkDeviceModule"/>.
    ///     </para>
    ///
    ///     <para>
    ///         Registration order: 7 of 8.  Disposed second-to-first (order index 6).
    ///     </para>
    /// </remarks>
    internal sealed class VulkanResourceModule :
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
        private static readonly string      LogContext  = "ResourceModule";

        // ═══ Owned: scene geometry and GPU resource allocations
        // TODO: private VulkanScene vkScene = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name => "VkResource";

        // TODO: public VulkanScene VkScene => vkScene;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initialises the Vulkan resource module.
        /// </summary>
        /// <param name="logger">Engine-wide logger.</param>
        public VulkanResourceModule(
            ILogger logger
            )
        {
            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "VkResourceModule constructed"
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

            // TODO: Resource creation deferred to Wire() where device context is available.
            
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
        ///     Resolves device context and allocates scene buffers and images.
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

            // TODO: var vkCore   = context.Get<VkCoreModule>();
            // TODO: var vkDevice = context.Get<VkDeviceModule>();
            // TODO: vkScene = new VulkanScene(vkCore.VkContext.Api, vkDevice.VkDevice.LogicalDevice, vkDevice.VkDevice.PhysicalDevice, logger);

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

            // TODO: ArgumentNullException.ThrowIfNull(vkScene, nameof(vkScene));
            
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
        ///     Uploads initial mesh geometry to GPU memory.
        /// </summary>
        public void Activate()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Activate phase started"
            );

            // TODO: vkScene.UploadInitialGeometry();

            logger.Info(
                LogCategory,
                LogContext,
                "Activate phase completed"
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
        ///     Frees all GPU buffer and image allocations owned by the scene.
        /// </summary>
        public void Dispose()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Disposing started"
            );

            // TODO: vkScene.Dispose();  // frees vertex/index buffers + GPU image memory

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose phase completed"
            );
        }
    }
}
