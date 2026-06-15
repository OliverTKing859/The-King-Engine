using TKingEngine.Abstractions.Engine.Core.Modules;
using TKingEngine.Abstractions.Engine.Core.Modules.Context;
using TKingEngine.Abstractions.Engine.Core.Runtime.Cycle;
using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkPipelineModule
{
    /// <summary>
    ///     Vulkan pipeline module responsible for the render pass,
    ///     graphics pipeline, pipeline layout, and transient shader modules.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Owned resources:
    ///         <list type="bullet">
    ///             <item><description>VkRenderPass</description></item>
    ///             <item><description>VkPipeline (graphics pipeline)</description></item>
    ///             <item><description>VkPipelineLayout</description></item>
    ///             <item><description>VkShaderModule (vertex + fragment — transient, destroyed after pipeline creation)</description></item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         Dependencies: <see cref="VkDeviceModule"/>, <see cref="VkSwapchainModule"/>.
    ///     </para>
    ///
    ///     <para>
    ///         Registration order: 4 of 8.  Disposed fifth-to-last (order index 3).
    ///     </para>
    /// </remarks>
    internal sealed class VulkanPipelineModule :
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
        private static readonly string      LogContext  = "PipelineModule";

        // ═══ Owned: graphics pipeline (render pass + pipeline + layout)
        // TODO: private VulkanGraphicsPipeline vkGraphicsPipeline = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name => "VkPipeline";

        // TODO: public VulkanGraphicsPipeline VkGraphicsPipeline => vkGraphicsPipeline;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initialises the Vulkan pipeline module.
        /// </summary>
        /// <param name="logger">Engine-wide logger.</param>
        public VulkanPipelineModule(
            ILogger logger
            )
        {
            this.logger = logger;

            logger.Debug(
                LogCategory,
                LogContext,
                "VkPipelineModule constructed"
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

            // TODO: Resource creation deferred to Wire() where device and swapchain are available.
            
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
        ///     Resolves device and swapchain modules, loads shader SPIR-V binaries,
        ///     creates the render pass, pipeline layout, and graphics pipeline.
        ///     Shader modules are destroyed immediately after pipeline creation.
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

            // TODO: var vkCore      = context.Get<VkCoreModule>();
            // TODO: var vkDevice    = context.Get<VkDeviceModule>();
            // TODO: var vkSwapchain = context.Get<VkSwapchainModule>();
            //
            // TODO: var vertShader  = new VulkanShaderModule(vkCore.VkContext.Api, vkDevice.VkDevice.LogicalDevice, "...vert.spv", logger);
            // TODO: var fragShader  = new VulkanShaderModule(vkCore.VkContext.Api, vkDevice.VkDevice.LogicalDevice, "...frag.spv", logger);
            //
            // TODO: vkGraphicsPipeline = new VulkanGraphicsPipeline(
            //           vkCore.VkContext.Api,
            //           vkDevice.VkDevice.LogicalDevice,
            //           vkSwapchain.VkSwapchain.Swapchain.RenderPass.Handle,
            //           vertShader.Handle,
            //           fragShader.Handle,
            //           logger
            //       );
            //
            // TODO: vertShader.Dispose();   // ─── transient: destroyed after pipeline bake
            // TODO: fragShader.Dispose();   // ─── transient: destroyed after pipeline bake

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

            // TODO: ArgumentNullException.ThrowIfNull(vkGraphicsPipeline, nameof(vkGraphicsPipeline));
            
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
        ///     Destroys the graphics pipeline, pipeline layout, and render pass.
        /// </summary>
        public void Dispose()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Disposing started"
            );

            // TODO: vkGraphicsPipeline.Dispose();  // destroys VkPipeline → VkPipelineLayout → VkRenderPass

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose phase completed"
            );
        }
    }
}
