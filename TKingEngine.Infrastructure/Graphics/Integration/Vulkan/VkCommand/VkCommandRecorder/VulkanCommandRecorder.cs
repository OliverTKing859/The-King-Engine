using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkPipeline.VkGraphicsPipeline;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkBuffer;

using VkBufferHandle = Silk.NET.Vulkan.Buffer;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkCommand.VkCommandRecorder
{
    /// <summary>
    ///     🌋 <b>Vulkan Command Recorder</b> responsible for recording low-level Vulkan vkCmd* commands into active command buffers.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides a lightweight abstraction for recording frequently used Vulkan command operations.
    ///         By executing <c>vkCmd*</c> API calls onto active command buffers while emitting trace diagnostics.
    ///     </para>
    ///     <para>
    ///         The primary command operations supported by this recorder include:
    ///         <list type="bullet">
    ///             <item>
    ///                 <term><see cref="SetViewport"/></term>
    ///                 <description>🖥️ <i>Sets dynamic viewport dimensions for the active render pipeline.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="SetScissor"/></term>
    ///                 <description>🖥️ <i>Sets dynamic scissor rectangles for clipping active rendering regions.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="BeginRenderPass"/></term>
    ///                 <description>🔁 <i>Begins a native Vulkan render pass using designated attachments and clear values.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="EndRenderPass"/></term>
    ///                 <description>🧹 <i>Finalizes render pass recording state inside the current command buffer.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         ⚠️ <i>Constraints:</i> The recorder assumes that command recording has already begun and performs no validation of Vulkan object states.
    ///         All supplied native handles must be valid and properly bound prior to calling recording methods.
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanCommandRecorder
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     _logger;

        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;

        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "CommandRecorder";

        /// <summary>🛠️ <i>Silk.NET Vulkan API reference.</i></summary>
        private readonly Vk _vkApi;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="VulkanCommandRecorder"/> class with Vulkan API bindings and logging diagnostics.
        /// </summary>
        /// <param name="vkApi">🛠️ <i>The Silk.NET Vulkan API entry point used for issuing command buffer operations.</i></param>
        /// <param name="logger">🖨️ <i>The engine logger instance used for recording diagnostics and call traces.</i></param>
        public VulkanCommandRecorder(
            Vk      vkApi,
            ILogger logger
            )
        {
            this._vkApi  = vkApi;
            this._logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SET VIEWPORT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖥️ Records a dynamic viewport state command (<c>vkCmdSetViewport</c>) into the target command buffer.
        /// </summary>
        /// <param name="commandBuffer">📦 <i>The active command buffer currently in the recording state.</i></param>
        /// <param name="extent">📋 <i>The 2D extent specifying the dimensions of the rendered viewport region.</i></param>
        public void SetViewport(
            CommandBuffer commandBuffer,
            Extent2D      extent
            )
        {
            Viewport viewport = new()
            {
                X        = 0,
                Y        = extent.Height,
                Width    = extent.Width,
                Height   = -(float)extent.Height,
                MinDepth = 0.0f,
                MaxDepth = 1.0f
            };

            _vkApi.CmdSetViewport(
                commandBuffer,
                0,
                1,
                &viewport
                );

            _logger.Trace(
                LogCategory,
                LogContext,
                $"CmdSetViewport | {extent.Width}x{extent.Height}"
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SET SCISSOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖥️ Records a dynamic scissor region command (<c>vkCmdSetScissor</c>) into the target command buffer.
        /// </summary>
        /// <param name="commandBuffer">📦 <i>The active command buffer currently in the recording state.</i></param>
        /// <param name="extent">📋 <i>The 2D extent defining the visible clipping rectangle for draw operations.</i></param>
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

            _vkApi.CmdSetScissor(
                commandBuffer,
                0,
                1,
                &scissor
                );

            _logger.Trace(
                LogCategory,
                LogContext,
                $"CmdSetScissor | {extent.Width}x{extent.Height}"
                );
        }

        public void BindPipeline(
            CommandBuffer          commandBuffer,
            VulkanGraphicsPipeline pipeline
            )
        {
            ArgumentNullException.ThrowIfNull(pipeline);
            if (!pipeline.IsValid || pipeline.IsDisposed)
                throw new InvalidOperationException(
                    "Cannot bind a disposed or invalid Vulkan graphics pipeline."
                    );

            if (commandBuffer.Handle == 0)
                throw new InvalidOperationException(
                    "Cannot bind a graphics pipeline to an invalid Vulkan command buffer."
                    );

            if (!pipeline.TryBeginRecordingUse())
                throw new InvalidOperationException(
                    "The Vulkan graphics pipeline became invalid before recording."
                    );

            try
            {
                _vkApi.CmdBindPipeline(
                    commandBuffer,
                    PipelineBindPoint.Graphics,
                    pipeline.Handle
                    );
            }

            finally
            {
                pipeline.EndRecordingUse();
            }
        }

        public void SetScissor(CommandBuffer commandBuffer, Rect2D scissor)
        {
            _vkApi.CmdSetScissor(
                commandBuffer,
                0,
                1,
                &scissor
                );
        }

        public void BindVertexBuffer(
            CommandBuffer commandBuffer,
            VulkanBuffer  vertexBuffer
            )
        {
            ArgumentNullException.ThrowIfNull(vertexBuffer);

            VkBufferHandle buffer = vertexBuffer.Handle;
            ulong offset = 0;

            _vkApi.CmdBindVertexBuffers(
                commandBuffer,
                firstBinding: 0,
                bindingCount: 1,
                &buffer,
                &offset
                );
        }

        public void BindDescriptorSet(
            CommandBuffer  commandBuffer,
            PipelineLayout pipelineLayout,
            DescriptorSet  descriptorSet
            )
        {
            _vkApi.CmdBindDescriptorSets(
                commandBuffer,
                PipelineBindPoint.Graphics,
                pipelineLayout,
                firstSet: 0,
                descriptorSetCount: 1,
                &descriptorSet,
                dynamicOffsetCount: 0,
                null
                );
        }

        public void PushConstants(
            CommandBuffer      commandBuffer,
            PipelineLayout     pipelineLayout,
            ReadOnlySpan<byte> data
            )
        {
            fixed (byte* pointer = data)
            {
                _vkApi.CmdPushConstants(
                    commandBuffer,
                    pipelineLayout,
                    ShaderStageFlags.VertexBit,
                    0,
                    (uint)data.Length,
                    pointer
                    );
            }
        }

        public void BindIndexBuffer(
            CommandBuffer commandBuffer,
            VulkanBuffer  indexBuffer
            )
            => BindIndexBuffer(
                commandBuffer,
                indexBuffer,
                IndexType.Uint32
                );

        public void BindIndexBuffer(
            CommandBuffer commandBuffer,
            VulkanBuffer  indexBuffer,
            IndexType     indexType
            )
        {
            ArgumentNullException.ThrowIfNull(indexBuffer);

            _vkApi.CmdBindIndexBuffer(
                commandBuffer,
                indexBuffer.Handle,
                offset: 0,
                indexType
                );
        }

        public void Draw(
            CommandBuffer commandBuffer,
            uint          vertexCount
            )
        {
            _vkApi.CmdDraw(
                commandBuffer,
                vertexCount,
                instanceCount: 1,
                firstVertex: 0,
                firstInstance: 0
                );
        }

        /// <summary>
        ///     Records an instanced non-indexed draw. One vertex stream is fetched
        ///     per instance while the bound vertex buffer supplies per-instance data.
        /// </summary>
        public void Draw(
            CommandBuffer commandBuffer,
            uint          vertexCount,
            uint          instanceCount
            )
        {
            _vkApi.CmdDraw(
                commandBuffer,
                vertexCount,
                instanceCount == 0 ? 1u : instanceCount,
                firstVertex: 0,
                firstInstance: 0
                );
        }

        public void DrawIndexed(
            CommandBuffer commandBuffer,
            uint          indexCount
            )
        {
            _vkApi.CmdDrawIndexed(
                commandBuffer,
                indexCount,
                instanceCount: 1,
                firstIndex: 0,
                vertexOffset: 0,
                firstInstance: 0
                );
        }

        public void DrawIndexed(
            CommandBuffer commandBuffer,
            uint          indexCount,
            uint          firstIndex,
            int           vertexOffset
            )
        {
            _vkApi.CmdDrawIndexed(
                commandBuffer,
                indexCount,
                instanceCount: 1,
                firstIndex,
                vertexOffset,
                firstInstance: 0
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RECORDING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔁 Records a render pass initialization command (<c>vkCmdBeginRenderPass</c>) into the target command buffer.
        /// </summary>
        /// <remarks>
        ///     Configures inline subpass execution over the full area defined by <paramref name="extent2D"/> and applies
        ///     the initial <paramref name="clearValue"/> to color attachment 0.
        /// </remarks>
        /// <param name="commandBuffer">📦 <i>The target command buffer currently open for command recording.</i></param>
        /// <param name="renderPass">🛣️ <i>The native render pass structure defining attachments and subpasses.</i></param>
        /// <param name="framebuffer">🖌️ <i>The target framebuffer object compatible with the specified render pass.</i></param>
        /// <param name="extent2D">📋 <i>The render area resolution covering the full framebuffer attachment.</i></param>
        /// <param name="clearValue">📦 <i>The initial clear color payload applied during pass initialization.</i></param>
        public void BeginRenderPass(
            CommandBuffer commandBuffer,
            RenderPass    renderPass,
            Framebuffer   framebuffer,
            Extent2D      extent2D,
            ClearValue    clearValue
            )
        {
            // ════════════════════════════════════════════════════════════════════════════════
            // STEP 1 — CLEAR VALUE
            // ════════════════════════════════════════════════════════════════════════════════
            // ═══ Stack-allocate a single clear value for the colour attachment (index 0)
            ClearValue clearValueBeginRenderPass = clearValue;

            // ════════════════════════════════════════════════════════════════════════════════
            // STEP 2 — RENDER PASS BEGIN INFO
            // ════════════════════════════════════════════════════════════════════════════════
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

            // ════════════════════════════════════════════════════════════════════════════════
            // STEP 3 — RECORD BEGIN RENDER PASS
            // ════════════════════════════════════════════════════════════════════════════════
            // ═══ Inline: subpass commands are recorded inline (no secondary command buffers)
            _vkApi.CmdBeginRenderPass(
                commandBuffer,
                &renderPassBeginInfo,
                SubpassContents.Inline
                );

            _logger.Trace(
                LogCategory,
                LogContext,
                $"CmdBeginRenderPass | Extent: {extent2D.Width}x{extent2D.Height}"
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // END RENDERPASS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Records a render pass completion command (<c>vkCmdEndRenderPass</c>) into the target command buffer.
        /// </summary>
        /// <param name="commandBuffer">📦 <i>The target command buffer executing within an active render pass context.</i></param>
        public void EndRenderPass(CommandBuffer commandBuffer)
        {
            _vkApi.CmdEndRenderPass(commandBuffer);

            _logger.Trace(
                LogCategory,
                LogContext,
                "CmdEndRenderPass recorded."
                );
        }
    }
}
