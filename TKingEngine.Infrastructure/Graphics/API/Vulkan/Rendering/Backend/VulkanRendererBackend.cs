using TKingEngine.Abstractions.Engine.Core.Frame;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkRenderModule.VkRendererResourcesSubModule;
using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkRenderModule.VkRendererSubModule;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.Rendering.Backend
{
    /// <summary>
    ///     Vulkan implementation of <see cref="IRendererBackend"/>.
    /// </summary>
    /// <remarks>
    ///     This backend acts as the ownership boundary of the entire Vulkan runtime stack.
    ///
    ///     It consists of two clearly separated responsibilities:
    ///
    ///     1. Resource Ownership Layer (<see cref="VulkanRendererResources"/>)
    ///        - Owns all Vulkan objects (device, swapchain, pipeline, scene, etc.)
    ///        - Responsible for deterministic disposal order
    ///
    ///     2. Frame Orchestration Layer (<see cref="VulkanRenderer"/>)
    ///        - Executes the per-frame Acquire → Record → Submit → Present loop
    ///        - Does NOT own any Vulkan resources
    ///
    ///     ⚠ ARCHITECTURAL NOTE:
    ///     This class is currently correctly thin, but its dependency graph is large.
    ///     If more systems are added (render graph, descriptor system, materials),
    ///     consider introducing a dedicated "RenderSystem" layer above VulkanRenderer.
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

        // ═══ Frame-loop orchestrator (does not own any resources)
        private readonly VulkanRenderer          vkRenderer;
        // ═══ Owned resources
        private readonly VulkanRendererResources vkResources;


        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Creates a Vulkan rendering backend from prebuilt Vulkan subsystems.
        /// </summary>
        /// <remarks>
        ///     All Vulkan objects must already be fully initialized before being passed in.
        ///     This class does NOT perform any Vulkan setup.
        /// </remarks>
        /// <param name="vkResources">
        ///     The complete Vulkan resource ownership graph. 
        ///     Contains all long-lived GPU and driver-level objects such as device, swapchain,
        ///     pipeline, command infrastructure, synchronization primitives, and scene data.
        ///     This object is responsible for deterministic Vulkan resource disposal.
        /// </param>
        /// <param name="vkRenderer">
        ///     The per-frame Vulkan renderer responsible for executing the render loop.
        ///     Orchestrates the Acquire → Record → Submit → Present cycle using injected
        ///     resources. Does not own any Vulkan resources itself.
        /// </param>
        /// <param name="logger">
        ///     Engine-wide logging instance used for diagnostics, debug tracing, and error reporting.
        ///     All backend-related log output is categorized under Vulkan logging context.
        /// </param>
        public VulkanRendererBackend(
            VulkanRendererResources vkResources,
            VulkanRenderer          vkRenderer,
            ILogger                 logger
            )
        {
            this.vkResources = vkResources;
            this.vkRenderer  = vkRenderer;
            this.logger      = logger;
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

            vkRenderer.RenderFrame();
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
                "VulkanRendererBackend disposing…"
            );

            vkResources.VKDevice.WaitIdle();

            vkResources.VKScene.Dispose();
            vkResources.VKGraphicsPipeline.Dispose();
            vkResources.VKSynchronization.Dispose();
            vkResources.VKCommandBuffer.Dispose();
            vkResources.VKCommandPool.Dispose();
            vkResources.VKSwapchain.Dispose();
            vkResources.VKDevice.Dispose();
            vkResources.VKSurface.Dispose();
            vkResources.VKContext.Dispose();
        }
    }
}
