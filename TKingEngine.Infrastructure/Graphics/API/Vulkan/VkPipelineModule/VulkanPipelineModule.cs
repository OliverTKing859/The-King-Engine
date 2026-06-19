using System;
using System.IO;

using TKingEngine.Abstractions.Engine.Core.Modules;
using TKingEngine.Abstractions.Engine.Core.Modules.Context;
using TKingEngine.Abstractions.Engine.Core.Runtime.Cycle;
using TKingEngine.Abstractions.Engine.Core.Runtime.Registry;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCoreModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkDeviceModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkPipelineModule.VkGraphicsPipelineSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkPipelineModule.VkShaderSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkSwapchainModule;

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

        // ═══ 
        private VulkanGraphicsPipeline vkGraphicsPipeline = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public string Name => "VkPipeline";

        public VulkanGraphicsPipeline VkGraphicsPipeline => vkGraphicsPipeline;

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

            // ═══ Resource creation deferred to Wire() where device and swapchain are available.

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

            var vkCore      = context.Get<VulkanCoreModule>();

            var vkDevice    = context.Get<VulkanDeviceModule>();

            var vkSwapchain = context.Get<VulkanSwapchainModule>();

            // ═══ Resolve RenderPass from the already-built swapchain
            var renderPassHandle = vkSwapchain.VkSwapchain.Swapchain!.RenderPass!.Handle;

            // ═══ Shader paths — adjust to your build output location
            var fragPath = @"C:\Users\OliverTKing\source\repos\TKing Engine\TKingEngine.Infrastructure\Graphics\API\Vulkan\Assets\Shaders\Triangle\triangle.frag.spv";
            var vertPath = @"C:\Users\OliverTKing\source\repos\TKing Engine\TKingEngine.Infrastructure\Graphics\API\Vulkan\Assets\Shaders\Triangle\triangle.vert.spv";

            // ═══ Transient shader modules — destroyed after pipeline bake
            var vertShader  = new VulkanShaderModule(
                vkCore.VkContext.Api,
                vkDevice.VkDevice.LogicalDevice,
                vertPath,
                logger
            );

            var fragShader  = new VulkanShaderModule(
                vkCore.VkContext.Api,
                vkDevice.VkDevice.LogicalDevice,
                fragPath,
                logger
            );

            vkGraphicsPipeline = new VulkanGraphicsPipeline(
                vkCore.VkContext.Api,
                vkDevice.VkDevice.LogicalDevice,
                vkSwapchain.VkSwapchain.Swapchain.RenderPass.Handle,
                vertShader.Handle,
                fragShader.Handle,
                logger
            );

            // ═══ Shader modules are transient — destroy immediately after pipeline bake
            vertShader.Dispose();   // ═══ transient: destroyed after pipeline bake
            fragShader.Dispose();   // ═══ transient: destroyed after pipeline bake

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

            ArgumentNullException.ThrowIfNull(vkGraphicsPipeline, nameof(vkGraphicsPipeline));
            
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

            vkGraphicsPipeline?.Dispose();  // ═══ destroys VkPipeline → VkPipelineLayout → VkRenderPass

            logger.Info(
                LogCategory,
                LogContext,
                "Dispose phase completed"
            );
        }
    }
}
