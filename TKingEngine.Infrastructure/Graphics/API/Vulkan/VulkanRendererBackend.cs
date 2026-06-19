using TKingEngine.Abstractions.Engine.Core.Frame;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkRenderModule.VkRendererResourcesSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkRenderModule.VkRendererSubModule;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan
{
    /// <summary>
    ///     Vulkan implementation of <see cref="IRendererBackend"/>.
    /// </summary>
    /// <remarks>
    ///     This backend acts as the ownership boundary of the entire Vulkan runtime stack.
    ///
    ///     It delegates the complete Vulkan lifecycle to <see cref="VulkanOrchestrator"/>,
    ///     which is responsible for:
    ///     - Module registration
    ///     - Build/Wire/Validate/Activate phases
    ///     - Runtime phase registration
    ///     - Dispose in reverse order
    ///
    ///     The backend itself no longer owns any Vulkan resources directly.
    ///     All resource ownership is delegated to the individual Vulkan modules
    ///     managed by the orchestrator.
    ///
    ///     <para>
    ///         Architecture: VulkanRendererBackend → VulkanOrchestrator → VulkanModules
    ///     </para>
    /// </remarks>
    public sealed unsafe class VulkanRendererBackend : IRendererBackend
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "RendererBackend";

        // ═══ Vulkan module orchestrator (composition root of Vulkan backend)
        private readonly VulkanOrchestrator vkOrchestrator;


        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates a Vulkan rendering backend with an orchestrator
        ///     responsible for the entire Vulkan module lifecycle.
        /// </summary>
        /// <remarks>
        ///     The orchestrator must already be constructed but NOT yet built.
        ///     The <see cref="Initialize"/> method will trigger the build pipeline.
        /// </remarks>
        /// <param name="orchestrator">
        ///     The Vulkan orchestrator that manages all Vulkan modules.
        ///     Responsible for build, wire, validate, activate, runtime, and dispose phases.
        /// </param>
        /// <param name="logger">
        ///     Engine-wide logging instance used for diagnostics, debug tracing, and error reporting.
        ///     All backend-related log output is categorized under Vulkan logging context.
        /// </param>
        public VulkanRendererBackend(
            VulkanOrchestrator vkOrchestrator,
            ILogger            logger
            )
        {
            this.vkOrchestrator = vkOrchestrator;
            this.logger         = logger;
        }

        // ════════════════════════════════════════════════════════════
        // INITIALIZE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Initialize()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Initializing Vulkan backend via orchestrator…"
            );

            vkOrchestrator.Build();

            logger.Info(
                LogCategory,
                LogContext,
                "VulkanRendererBackend initialized."
            );
        }

        // ════════════════════════════════════════════════════════════
        // RENDERFRAME
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     The frameContext contains engine-level timing data only.
        ///     It is intentionally NOT used for Vulkan synchronization,
        ///     which is fully encapsulated inside <see cref="VulkanRenderer"/>.
        /// </remarks>
        public void RenderFrame(FrameContext frameContext)
        {
            logger.Trace(
                LogCategory,
                LogContext,
                $"RenderFrame | FrameId={frameContext.FrameId} | DeltaTime={frameContext.DeltaTime:F4}");

            // TODO: Delegate to VulkanRenderModule via orchestrator context
            // var renderModule = orchestrator.Get<VulkanRenderModule>();
            // renderModule.VkRenderer.RenderFrame();
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE (reverse construction order)
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            logger.Info(
                LogCategory,
                LogContext,
                "Disposing Vulkan backend via orchestrator…"
            );

            vkOrchestrator.Dispose();

            logger.Info(
                LogCategory,
                LogContext,
                "VulkanRendererBackend disposed."
            );
        }
    }
}
