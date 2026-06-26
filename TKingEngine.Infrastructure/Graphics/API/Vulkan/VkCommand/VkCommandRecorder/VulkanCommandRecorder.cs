using Silk.NET.Vulkan;

using TKingEngine.Abstractions.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkCommand.VkCommandRecorder
{
    /// <summary>
    ///     Records Vulkan rendering commands into command buffers.
    ///
    ///     This class provides a high-level recording API for common render pass
    ///     operations and encapsulates the underlying Vulkan command recording calls.
    ///     It is responsible for translating engine rendering actions into
    ///     <c>vkCmd*</c> commands while providing diagnostic logging for debugging
    ///     and validation purposes.
    ///
    ///     The recorder does not own command buffers, render passes, or framebuffers.
    ///     All supplied Vulkan resources must be valid and in the correct state
    ///     before recording commands.
    /// </summary>
    internal sealed unsafe class VulkanCommandRecorder
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "CommandRecorder";

        // ═══ Silk.NET Vulkan API reference
        private readonly Vk vkApi;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of <see cref="VulkanCommandRecorder"/>.
        /// </summary>
        /// <param name="vkApi">
        ///     The Silk.NET Vulkan API entry point.
        /// </param>
        /// <param name="logger">
        ///     The engine logger used for diagnostics.
        /// </param>
        public VulkanCommandRecorder(
            Vk      vkApi,
            ILogger logger
            )
        {
            this.vkApi  = vkApi;
            this.logger = logger;
        }

        public void SetViewport(
            CommandBuffer commandBuffer,
            Extent2D      extent
            )
        {
            Viewport viewport = new()
            {
                X        = 0,
                Y        = 0,
                Width    = extent.Width,
                Height   = extent.Height,
                MinDepth = 0.0f,
                MaxDepth = 1.0f
            };

            vkApi.CmdSetViewport(
                commandBuffer,
                0,
                1,
                &viewport
            );

            logger.Trace(
                LogCategory,
                LogContext,
                $"CmdSetViewport | {extent.Width}x{extent.Height}"
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Records a <c>vkCmdSetScissor</c> command into the supplied command buffer.
        ///     Must be called before any draw commands when the pipeline uses dynamic scissor state.
        /// </summary>
        /// <param name="commandBuffer">
        ///     The command buffer to record into. Must be in the recording state.
        /// </param>
        /// <param name="extent">
        ///     The swapchain extent used to define the scissor rectangle.
        /// </param>
        public void SetScissor(
            CommandBuffer commandBuffer,
            Extent2D      extent
            )
        {
            Rect2D scissor = new()
            {
                Offset = new Offset2D(0, 0),
                Extent = extent
            };

            vkApi.CmdSetScissor(
                commandBuffer,
                0,
                1,
                &scissor
            );

            logger.Trace(
                LogCategory,
                LogContext,
                $"CmdSetScissor | {extent.Width}x{extent.Height}"
            );
        }


        // ════════════════════════════════════════════════════════════
        // RECORDING
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Records a <c>vkCmdBeginRenderPass</c> command into the supplied command buffer.
        ///     The render pass area covers the full <paramref name="extent"/> and uses
        ///     <paramref name="clearValue"/> as the colour clear value for attachment 0.
        /// </summary>
        /// <param name="commandBuffer">
        ///     The command buffer to record into. Must be in the recording state.
        /// </param>
        /// <param name="renderPass">
        ///     The render pass to begin.
        /// </param>
        /// <param name="framebuffer">
        ///     The framebuffer compatible with <paramref name="renderPass"/> for this frame.
        /// </param>
        /// <param name="extent2D">
        ///     The render area extent (width × height) — typically the swapchain extent.
        /// </param>
        /// <param name="clearValue">
        ///     The clear value applied to the colour attachment at the start of the render pass.
        /// </param>
        public void BeginRenderPass(
            CommandBuffer commandBuffer,
            RenderPass    renderPass,
            Framebuffer   framebuffer,
            Extent2D      extent2D,
            ClearValue    clearValue
            )
        {
            // ════════════════════════════════════════════════════════════
            // STEP 1 — CLEAR VALUE
            // ════════════════════════════════════════════════════════════
            // ═══ Stack-allocate a single clear value for the colour attachment (index 0)
            ClearValue clearValueBeginRenderPass = clearValue;

            // ════════════════════════════════════════════════════════════
            // STEP 2 — RENDER PASS BEGIN INFO
            // ════════════════════════════════════════════════════════════
            RenderPassBeginInfo renderPassBeginInfo = new()
            {
                SType       = StructureType.RenderPassBeginInfo,
                RenderPass  = renderPass,
                Framebuffer = framebuffer,

                // ═══ Render area covers the full swapchain extent starting at origin
                RenderArea = new Rect2D
                {
                    Offset = new Offset2D { X = 0, Y = 0 },
                    Extent = extent2D
                },

                // ═══ One clear value — maps to color attachment at index 0
                ClearValueCount = 1,
                PClearValues    = &clearValueBeginRenderPass
            };

            // ════════════════════════════════════════════════════════════
            // STEP 3 — RECORD BEGIN RENDER PASS
            // ════════════════════════════════════════════════════════════
            // ═══ Inline: subpass commands are recorded inline (no secondary command buffers)
            vkApi.CmdBeginRenderPass(
                commandBuffer,
                &renderPassBeginInfo,
                SubpassContents.Inline
                );

            logger.Trace(
                LogCategory,
                LogContext,
                $"CmdBeginRenderPass | Extent: {extent2D.Width}x{extent2D.Height}"
            );
        }

        /// <summary>
        ///     Records a <c>vkCmdEndRenderPass</c> command into the supplied command buffer.
        ///     Must be called after all subpass draw commands and before
        ///     <c>VulkanCommandBuffer.End()</c>.
        /// </summary>
        /// <param name="commandBuffer">
        ///     The command buffer to record into. Must be in the recording state and
        ///     inside an active render pass.
        /// </param>
        public void EndRenderPass(CommandBuffer commandBuffer)
        {
            vkApi.CmdEndRenderPass(commandBuffer);

            logger.Trace(
                LogCategory,
                LogContext,
                "CmdEndRenderPass recorded."
            );
        }
    }
}
