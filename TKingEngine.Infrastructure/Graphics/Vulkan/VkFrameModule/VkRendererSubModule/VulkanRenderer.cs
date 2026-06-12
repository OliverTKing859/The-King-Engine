using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

using System;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Infrastructure.Graphics.Vulkan.VkCommandModule.VkCommandBufferSubModule;
using TKingEngine.Infrastructure.Graphics.Vulkan.VkCommandModule.VkCommandRecorderSubModule;
using TKingEngine.Infrastructure.Graphics.Vulkan.VkSwapchainModule.VkSwapchainManagerSubModule;
using TKingEngine.Infrastructure.Graphics.Vulkan.VkSwapchainModule.VkSwapchainSubModule;
using TKingEngine.Infrastructure.Graphics.Vulkan.VkFrameModule.VkSynchronizationSubModule;
using TKingEngine.Infrastructure.Graphics.Vulkan.VkPipelineModule.VkRenderPassSubModule;
using TKingEngine.Infrastructure.Graphics.Vulkan.VkPipelineModule.VkGraphicsPipelineSubModule;
using TKingEngine.Infrastructure.Graphics.Vulkan.VkSceneModule.VkSceneSubModule;
using TKingEngine.Infrastructure.Graphics.Vulkan.VkSwapchainModule.VkFrameBufferSubModule;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.VkFrameModule.VkRendererSubModule
{
    /// <summary>
    /// Orchestrates the per-frame Vulkan rendering workflow for the TKing Engine.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="VulkanRenderer"/> is the single point of authority for the
    /// <c>Acquire → Record → Submit → Present</c> frame loop. It does NOT own
    /// any Vulkan resource. Every handle it uses (swapchain, render pass,
    /// framebuffers, command buffer, synchronization primitives) is injected
    /// at construction time and managed by its respective dedicated class.
    /// </para>
    /// <para>
    /// Frame sequence executed by <see cref="RenderFrame"/>:
    /// </para>
    /// <list type="number">
    ///   <item><description>Guard against window minimization and stale swapchains.</description></item>
    ///   <item><description>Wait for the in-flight GPU fence (CPU–GPU sync).</description></item>
    ///   <item><description>Acquire the next available swapchain image.</description></item>
    ///   <item><description>Reset the in-flight fence for reuse.</description></item>
    ///   <item><description>Reset the command buffer.</description></item>
    ///   <item><description>Begin command buffer recording.</description></item>
    ///   <item><description>Record render pass (clear colour only — no pipelines, no draw calls).</description></item>
    ///   <item><description>End command buffer recording.</description></item>
    ///   <item><description>Submit the command buffer to the graphics queue.</description></item>
    ///   <item><description>Present the rendered image to the presentation queue.</description></item>
    ///   <item><description>Log successful frame completion.</description></item>
    /// </list>
    /// <para>
    /// Future extensions: pipeline binding, draw calls, depth buffering,
    /// multi-frame-in-flight, explicit swapchain recreation callbacks.
    /// </para>
    /// </remarks>

    // ════════════════════════════════════════════════════════════
    // 🚨 CRITICAL TODO — DYNAMIC VIEWPORT & SCISSOR STATE
    // ════════════════════════════════════════════════════════════
    //
    // Die Pipeline ist bereits auf "Dynamic State" ausgelegt,
    // aber der Renderer setzt aktuell KEIN Viewport und KEIN Scissor.
    //
    // ❗ PROBLEM:
    // Vulkan erwartet bei Dynamic Viewport/Scissor explizite SetCalls
    // im Command Buffer. Ohne diese entsteht entweder:
    //
    // - Validation Errors (VK_VALIDATION)
    // - Undefined Rendering Behavior
    // - Falsche oder nicht skalierende Ausgabe bei Resize
    //
    // ════════════════════════════════════════════════════════════
    // 📍 RICHTIGE POSITION IM RENDER FLOW:
    //
    //   BeginRenderPass(...)
    //        ↓
    //   CmdSetViewport(...)   ← FEHLT
    //   CmdSetScissor(...)    ← FEHLT
    //        ↓
    //   CmdBindPipeline(...)
    //   CmdBindVertexBuffers(...)
    //   CmdDraw(...)
    // ════════════════════════════════════════════════════════════
    //
    // ════════════════════════════════════════════════════════════
    // 🧠 ZUKÜNFTIGE IMPLEMENTATION
    // ════════════════════════════════════════════════════════════
    //
    // Viewport viewport = new()
    // {
    //     X = 0,
    //     Y = 0,
    //     Width = swapchainExtent.Width,
    //     Height = swapchainExtent.Height,
    //     MinDepth = 0f,
    //     MaxDepth = 1f
    // };
    //
    // vkApi.CmdSetViewport(
    //     commandBufferHandle,
    //     0,
    //     1,
    //     &viewport
    // );
    //
    // Rect2D scissor = new()
    // {
    //     Offset = new Offset2D(0, 0),
    //     Extent = swapchainExtent
    // };
    //
    // vkApi.CmdSetScissor(
    //     commandBufferHandle,
    //     0,
    //     1,
    //     &scissor
    // );
    //
    // ════════════════════════════════════════════════════════════
    // ⚠️ WICHTIG:
    // Diese Calls sind NICHT optional, sobald Pipeline Dynamic State
    // für Viewport/Scissor aktiviert ist.
    // ════════════════════════════════════════════════════════════
    public sealed unsafe class VulkanRenderer
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "Renderer";

        // ═══ Silk.NET Vulkan API entry point — required for raw vkQueueSubmit
        private readonly Vk     vkApi;
        // ═══ Logical device — required for vkAcquireNextImageKHR
        private readonly Device vkDevice;
        // ═══ Owns the binary semaphores and the in-flight fence
        private readonly VulkanSynchronization vkSynchronization;

        // ═══ Graphics queue — receives the submitted command buffer
        private readonly Queue graphicsQueue;
        // ═══ Presentation queue — receives the present request
        private readonly Queue presentQueue;

        // ═══ VK_KHR_swapchain extension — wraps AcquireNextImage and QueuePresent
        private readonly KhrSwapchain           khrSwapchain;
        // ═══ Manages swapchain lifecycle; exposes extent, render pass and framebuffers
        private readonly VulkanSwapchainManager vkSwapchainManager;

        // ═══ Owns the primary VkCommandBuffer used for all per-frame recording
        private readonly VulkanCommandBuffer   vkCommandBuffer;
        // ═══ Stateless recorder that emits vkCmd* calls into a command buffer
        private readonly VulkanCommandRecorder vkCommandRecorder;

        // ═══ Encapsulates Vulkan graphics pipeline state including shaders
        private readonly VulkanGraphicsPipeline vkGraphicsPipeline;

        // ═══ CPU-side scene container for Vulkan rendering.
        private readonly VulkanScene vkScene;

        // ════════════════════════════════════════════════════════════
        // CONSTANTS
        // ════════════════════════════════════════════════════════════
        // ═══ Indefinite fence wait — standard pattern for single-frame-in-flight
        private const ulong FenceTimeoutInfinite        = ulong.MaxValue;
        // ═══ Indefinite image acquisition timeout — matches fence timeout policy
        private const ulong ImageAcquireTimeoutInfinite = ulong.MaxValue;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of <see cref="VulkanRenderer"/>.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The renderer stores references to all injected dependencies but does not
        /// create, own, or destroy any Vulkan resource itself. All objects passed
        /// here must remain valid for the entire lifetime of this renderer.
        /// </para>
        /// </remarks>
        /// <param name="vkApi">
        /// The Silk.NET Vulkan API entry point used to issue raw Vulkan commands
        /// not covered by Silk extension wrappers (e.g. <c>vkQueueSubmit</c>).
        /// </param>
        /// <param name="vkDevice">
        /// The logical Vulkan device. Required for swapchain image acquisition.
        /// </param>
        /// <param name="graphicsQueue">
        /// The Vulkan queue on which command buffers are submitted for GPU execution.
        /// Must belong to a graphics-capable queue family.
        /// </param>
        /// <param name="presentQueue">
        /// The Vulkan queue used for swapchain image presentation.
        /// May be identical to <paramref name="graphicsQueue"/> on hardware where
        /// graphics and present share a queue family.
        /// </param>
        /// <param name="khrSwapchain">
        /// Silk.NET wrapper for the <c>VK_KHR_swapchain</c> device extension.
        /// Used to acquire swapchain images and submit present requests.
        /// </param>
        /// <param name="vkSwapchainManager">
        /// Manages the full swapchain lifecycle, including deferred recreation,
        /// render pass, and framebuffer ownership. The renderer reads — but never
        /// modifies — the state exposed through this manager.
        /// </param>
        /// <param name="vkCommandBuffer">
        /// Wrapper around the primary <c>VkCommandBuffer</c> used for recording
        /// per-frame render commands. Exposes <c>Reset</c>, <c>Begin</c>, and <c>End</c>.
        /// </param>
        /// <param name="vkCommandRecorder">
        /// Stateless helper responsible for recording individual <c>vkCmd*</c> commands
        /// (e.g. <c>vkCmdBeginRenderPass</c>, <c>vkCmdEndRenderPass</c>) into a
        /// provided <c>VkCommandBuffer</c> handle.
        /// </param>
        /// <param name="vkSynchronization">
        /// Owns the three synchronization primitives needed for single-frame-in-flight
        /// rendering: <c>imageAvailableSemaphore</c>, <c>renderFinishedSemaphore</c>,
        /// and <c>inFlightFence</c>.
        /// </param>
        /// <param name="vkGraphicsPipeline">
        /// Encapsulates the fully created Vulkan graphics pipeline including
        /// shader stages, input assembly, rasterizer and color blending state.
        /// This object represents immutable GPU pipeline state and is bound
        /// per-frame during rendering.
        /// </param>
        /// <param name="vkScene">
        /// Provides renderable scene data (meshes, vertex buffers, draw counts).
        /// Acts as CPU-side scene representation that feeds GPU resources
        /// during command buffer recording.
        /// </param>
        /// <param name="logger">
        /// Engine logger. All log calls from this class use the category
        /// <c>"VULKAN:Renderer"</c>.
        /// </param>
        public VulkanRenderer(
            Vk                     vkApi,
            Device                 vkDevice,
            Queue                  graphicsQueue,
            Queue                  presentQueue,
            KhrSwapchain           khrSwapchain,
            VulkanSwapchainManager vkSwapchainManager,
            VulkanCommandBuffer    vkCommandBuffer,
            VulkanCommandRecorder  vkCommandRecorder,
            VulkanSynchronization  vkSynchronization,
            VulkanGraphicsPipeline vkGraphicsPipeline,
            VulkanScene            vkScene,
            ILogger                logger
            )
        {
            this.vkApi              = vkApi;
            this.vkDevice           = vkDevice;
            this.graphicsQueue      = graphicsQueue;
            this.presentQueue       = presentQueue;
            this.khrSwapchain       = khrSwapchain;
            this.vkSwapchainManager = vkSwapchainManager;
            this.vkCommandBuffer    = vkCommandBuffer;
            this.vkCommandRecorder  = vkCommandRecorder;
            this.vkSynchronization  = vkSynchronization;
            this.vkScene            = vkScene;
            this.vkGraphicsPipeline = vkGraphicsPipeline;
            this.logger             = logger;

            logger.Info(
                LogCategory,
                LogContext,
                "Renderer initialized successfully."
            );
        }

        // ════════════════════════════════════════════════════════════════════
        // PUBLIC FRAME LOOP
        // ════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Executes a complete single-frame rendering cycle.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This method must be called once per engine tick from the main game loop.
        /// It is not thread-safe and must always be called from the same thread that
        /// owns the Vulkan logical device and the presentation surface.
        /// </para>
        /// <para>
        /// The method returns early (without throwing) under the following conditions:
        /// </para>
        /// <list type="bullet">
        ///   <item>
        ///     <description>
        ///       The window is currently minimized — the swapchain has a zero extent
        ///       and no valid images can be acquired.
        ///     </description>
        ///   </item>
        ///   <item>
        ///     <description>
        ///       The swapchain is out of date or suboptimal at image acquisition
        ///       (<c>VK_ERROR_OUT_OF_DATE_KHR</c> or <c>VK_SUBOPTIMAL_KHR</c>).
        ///       Swapchain recreation is handled by <see cref="VulkanSwapchainManager"/>
        ///       at the beginning of the next frame.
        ///     </description>
        ///   </item>
        ///   <item>
        ///     <description>
        ///       The swapchain is out of date or suboptimal at presentation
        ///       (<c>VK_ERROR_OUT_OF_DATE_KHR</c> or <c>VK_SUBOPTIMAL_KHR</c>).
        ///     </description>
        ///   </item>
        /// </list>
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        /// Thrown when <c>vkQueueSubmit</c> returns a non-success Vulkan result.
        /// A failed queue submission indicates an unrecoverable rendering error.
        /// </exception>
        public void RenderFrame()
        {
            // ════════════════════════════════════════════════════════════════
            // GUARD — SWAPCHAIN VALIDITY AND MINIMIZATION CHECK
            // ════════════════════════════════════════════════════════════════
            // ═══ EnsureSwapchain processes any deferred swapchain recreation
            // ═══ requests that were queued by resize events on the event bus.
            // ═══ Returns false when the window is minimized (zero extent) —
            // ═══ rendering must be skipped entirely in that state because
            // ═══ Vulkan cannot acquire images from a zero-extent swapchain.
            if (!vkSwapchainManager.EnsureSwapchain())
            {
                logger.Trace(
                    LogCategory,
                    LogContext,
                    "RenderFrame skipped — swapchain not ready (window minimized or swapchain invalid)."
                );

                return;
            }

            // ════════════════════════════════════════════════════════════════
            // RESOLVE ACTIVE SWAPCHAIN RESOURCES
            // ════════════════════════════════════════════════════════════════
            // ═══ Capture the active swapchain, render pass, and framebuffer
            // ═══ references once per frame to avoid repeated null-checks and
            // ═══ repeated property dereferencing in the hot path below.
            // ═══ All three are guaranteed non-null after a successful EnsureSwapchain().
            VulkanSwapchain activeSwapchain = vkSwapchainManager.Swapchain
                ?? throw new InvalidOperationException(
                    "EnsureSwapchain() returned true but Swapchain is null. " +
                    "This indicates an internal engine state inconsistency."
            );

            VulkanRenderPass activeRenderPass = activeSwapchain.RenderPass
                ?? throw new InvalidOperationException(
                    "EnsureSwapchain() returned true but RenderPass is null. " +
                    "This indicates an internal engine state inconsistency."
            );

            VulkanFrameBuffer activeFrameBuffer = activeSwapchain.FrameBuffer
                ?? throw new InvalidOperationException(
                    "EnsureSwapchain() returned true but FrameBuffer is null. " +
                    "This indicates an internal engine state inconsistency."
            );

            // ════════════════════════════════════════════════════════════════
            // STEP 1 — WAIT FOR GPU COMPLETION (CPU–GPU FENCE)
            // ════════════════════════════════════════════════════════════════
            // ═══ Block the CPU thread until the GPU signals that the previous
            // ═══ frame has fully completed execution. This prevents the CPU
            // ═══ from overwriting command buffers or semaphores still in use.
            // ═══ WaitForFrameFence internally calls vkWaitForFences with an
            // ═══ indefinite timeout and throws on failure.
            logger.Trace(
                LogCategory,
                LogContext,
                "STEP 1 | Waiting for in-flight fence — blocking until previous frame completes."
            );

            vkSynchronization.WaitForFrameFence();

            // ════════════════════════════════════════════════════════════════
            // STEP 2 — ACQUIRE NEXT SWAPCHAIN IMAGE
            // ════════════════════════════════════════════════════════════════
            // ═══ Request the next available swapchain image from the
            // ═══ presentation engine. The image will be ready for writing
            // ═══ once imageAvailableSemaphore is signaled.
            // ═══
            // ═══ VK_ERROR_OUT_OF_DATE_KHR — the swapchain is no longer
            // ═══ compatible with the surface (e.g. after a resize). Return
            // ═══ early; the swapchain manager will recreate it next frame.
            // ═══
            // ═══ VK_SUBOPTIMAL_KHR — the swapchain still works but is no
            // ═══ longer a perfect match. Log and return; the manager will
            // ═══ handle recreation at the next safe frame boundary.
            logger.Trace(
                LogCategory,
                LogContext,
                "STEP 2 | Acquiring next swapchain image."
            );

            // ═══ Capture the semaphore handle into a local variable so its
            // ═══ address can be passed via an unmanaged pointer to the Vulkan API.
            Semaphore imageAvailableSemaphore = vkSynchronization.ImageAvailableSemaphore;
            uint imageIndex;

            Result acquireResult = khrSwapchain.AcquireNextImage(
                vkDevice,
                activeSwapchain.Handle,
                ImageAcquireTimeoutInfinite,
                imageAvailableSemaphore,
                // ═══ No fence on the acquire side — semaphore synchronization is used instead
                default,
                &imageIndex
            );

            if (acquireResult == Result.ErrorOutOfDateKhr)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"STEP 2 | vkAcquireNextImageKHR returned VK_ERROR_OUT_OF_DATE_KHR. " +
                    $"Swapchain is no longer compatible. Skipping frame — swapchain will be " +
                    $"recreated on next frame entry."
                );

                return;
            }

            if (acquireResult == Result.SuboptimalKhr)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"STEP 2 | vkAcquireNextImageKHR returned VK_SUBOPTIMAL_KHR. " +
                    $"Swapchain is suboptimal. Skipping frame — swapchain will be " +
                    $"recreated on next frame entry."
                );

                return;
            }

            logger.Trace(
                LogCategory,
                LogContext,
                $"STEP 2 | Swapchain image acquired successfully. ImageIndex: {imageIndex}"
            );

            // ════════════════════════════════════════════════════════════════
            // STEP 3 — RESET THE IN-FLIGHT FENCE
            // ════════════════════════════════════════════════════════════════
            // ═══ The fence must be reset to the unsignaled state AFTER a
            // ═══ successful image acquisition and BEFORE the next queue
            // ═══ submission that will signal it again. Resetting before
            // ═══ acquisition would create a race condition on the very first
            // ═══ frame where the fence starts in the signaled state.
            logger.Trace(
                LogCategory,
                LogContext,
                "STEP 3 | Resetting in-flight fence."
            );

            vkSynchronization.ResetFrameFence();

            // ════════════════════════════════════════════════════════════════
            // STEP 4 — RESET THE COMMAND BUFFER
            // ════════════════════════════════════════════════════════════════
            // ═══ Return the command buffer to its initial (empty) state so
            // ═══ new commands can be recorded into it. This is valid because
            // ═══ the parent VkCommandPool was created with
            // ═══ VK_COMMAND_POOL_CREATE_RESET_COMMAND_BUFFER_BIT.
            logger.Trace(
                LogCategory,
                LogContext,
                "STEP 4 | Resetting command buffer."
            );

            vkCommandBuffer.Reset();

            // ════════════════════════════════════════════════════════════════
            // STEP 5 — BEGIN COMMAND BUFFER RECORDING
            // ════════════════════════════════════════════════════════════════
            // ═══ Transition the command buffer to the recording state.
            // ═══ VulkanCommandBuffer.Begin() internally uses
            // ═══ VK_COMMAND_BUFFER_USAGE_ONE_TIME_SUBMIT_BIT, which is optimal
            // ═══ for per-frame single-submit workloads.
            logger.Trace(
                LogCategory,
                LogContext,
                "STEP 5 | Beginning command buffer recording."
            );

            vkCommandBuffer.Begin();

            // ════════════════════════════════════════════════════════════════
            // STEP 6 — RECORD RENDER PASS (CLEAR ONLY)
            // ════════════════════════════════════════════════════════════════
            // ═══ Record a complete render pass that clears the colour attachment
            // ═══ to solid black (RGBA = 0, 0, 0, 1). No pipelines, no draw
            // ═══ calls, and no shaders are involved at this stage.
            // ═══
            // ═══ The framebuffer selected here MUST correspond to the image
            // ═══ index that was acquired in STEP 2 — they are paired 1:1.
            logger.Trace(
                LogCategory,
                LogContext,
                $"STEP 6 | Recording render pass. " +
                $"Extent: {activeSwapchain.Extent.Width}×{activeSwapchain.Extent.Height} | " +
                $"FramebufferIndex: {imageIndex}"
            );

            // ═══ RGBA clear colour — solid opaque black.
            // ═══ Only the colour attachment (index 0) is cleared at this stage.
            // ═══ Depth/stencil clear values are not required until depth buffering
            // ═══ is implemented.
            ClearValue clearValue = new()
            {
                Color = new ClearColorValue
                {
                    Float32_0 = 0.0f,   // ═══ Red   channel — 0.0 (black)
                    Float32_1 = 0.0f,   // ═══ Green channel — 0.0 (black)
                    Float32_2 = 0.0f,   // ═══ Blue  channel — 0.0 (black)
                    Float32_3 = 1.0f    // ═══ Alpha channel — 1.0 (fully opaque)
                }
            };

            // ═══ Retrieve the native handles needed by the recorder.
            // ═══ These are value types so local copies are safe and inexpensive.
            CommandBuffer commandBufferHandle = vkCommandBuffer.Handle;
            RenderPass    renderPassHandle    = activeRenderPass.Handle;
            Framebuffer   frameBufferHandle   = activeFrameBuffer.Framebuffers[imageIndex];
            Extent2D      swapchainExtent     = activeSwapchain.Extent;

            vkCommandRecorder.BeginRenderPass(
                commandBufferHandle,
                renderPassHandle,
                frameBufferHandle,
                swapchainExtent,
                clearValue
            );

            vkCommandRecorder.SetViewport(
                commandBufferHandle,
                swapchainExtent
            );

            vkCommandRecorder.SetScissor(
                commandBufferHandle,
                swapchainExtent
            );

            // ════════════════════════════════════════════════════════════════
            // STEP 6.1 — BIND PIPELINE
            // ════════════════════════════════════════════════════════════════
            vkApi.CmdBindPipeline(
                commandBufferHandle,
                PipelineBindPoint.Graphics,
                vkGraphicsPipeline.Handle
            );

            // ════════════════════════════════════════════════════════════════
            // STEP 6.2 — BIND VERTEX BUFFER
            // ════════════════════════════════════════════════════════════════
            ulong offset = 0;

            var buffer = vkScene.TriangleMesh.VertexBuffer.Buffer;

            vkApi.CmdBindVertexBuffers(
                commandBufferHandle,
                0,
                1,
                in buffer,
                ref offset
            );

            // ════════════════════════════════════════════════════════════════
            // STEP 6.3 — DRAW CALL
            // ════════════════════════════════════════════════════════════════
            vkApi.CmdDraw(
                commandBufferHandle,
                vertexCount: vkScene.TriangleMesh.VertexCount,
                instanceCount: 1,
                firstVertex: 0,
                firstInstance: 0
            );

            // ════════════════════════════════════════════════════════════════
            // END RENDER PASS
            // ════════════════════════════════════════════════════════════════
            // ═══ End the render pass. At this point all colour attachment stores
            // ═══ are finalised and the image layout transitions to PresentSrcKhr
            // ═══ as specified in the render pass dependency chain.
            vkCommandRecorder.EndRenderPass(commandBufferHandle);

            // ════════════════════════════════════════════════════════════════
            // STEP 7 — END COMMAND BUFFER RECORDING
            // ════════════════════════════════════════════════════════════════
            // ═══ Finalise the command buffer. After this call the buffer is
            // ═══ in the executable state and may be submitted to a queue.

            logger.Trace(
                LogCategory,
                LogContext,
                "STEP 7 | Ending command buffer recording."
            );

            vkCommandBuffer.End();

            // ════════════════════════════════════════════════════════════════
            // STEP 8 — SUBMIT COMMAND BUFFER TO THE GRAPHICS QUEUE
            // ════════════════════════════════════════════════════════════════
            // ═══ Build and submit a VkSubmitInfo that wires up the three
            // ═══ synchronization objects:
            // ═══
            // ═══   Wait  semaphore : imageAvailableSemaphore
            // ═══     → GPU stalls colour-attachment writes until the presentation
            // ═══       engine signals that the image is ready.
            // ═══
            // ═══   Signal semaphore : renderFinishedSemaphore
            // ═══     → Signaled when all GPU commands have completed, unblocking
            // ═══       the presentation engine.
            // ═══
            // ═══   Signal fence : inFlightFence
            // ═══     → Signaled when the GPU is done, allowing the CPU to proceed
            // ═══       on the next frame (STEP 1 of the next iteration).
            // ═══
            // ═══   Wait stage : PipelineStageColorAttachmentOutputBit
            // ═══     → The wait is deferred to the earliest stage that actually
            // ═══       writes to the colour attachment, maximising GPU parallelism
            // ═══       by allowing earlier stages to run ahead of the wait.
            logger.Trace(
                LogCategory,
                LogContext,
                "STEP 8 | Submitting command buffer to graphics queue."
            );

            // ═══ Capture semaphore and fence handles into locals so that their
            // ═══ managed addresses are stable across the fixed pointer expressions.
            Semaphore waitSemaphore   = vkSynchronization.ImageAvailableSemaphore;
            Semaphore signalSemaphore = vkSynchronization.RenderFinishedSemaphore;
            Fence     inFlightFence   = vkSynchronization.InFlightFence;

            // ═══ The pipeline stage at which the GPU must wait for imageAvailableSemaphore.
            PipelineStageFlags colorAttachmentOutputStage =
                PipelineStageFlags.ColorAttachmentOutputBit;

            SubmitInfo submitInfo = new()
            {
                SType = StructureType.SubmitInfo,

                // ═══ Wait semaphore — blocks colour-output stage until image is available
                WaitSemaphoreCount = 1,
                PWaitSemaphores    = &waitSemaphore,
                PWaitDstStageMask  = &colorAttachmentOutputStage,

                // ═══ Command buffer to execute
                CommandBufferCount = 1,
                PCommandBuffers    = &commandBufferHandle,

                // ═══ Signal semaphore — notifies the presentation engine when done
                SignalSemaphoreCount = 1,
                PSignalSemaphores    = &signalSemaphore
            };

            // ═══ Submit — signals inFlightFence upon GPU completion so that
            // ═══ STEP 1 of the next frame can unblock the CPU.
            Result submitResult = vkApi.QueueSubmit(
                graphicsQueue,
                submitCount: 1,
                &submitInfo,
                inFlightFence
            );

            if (submitResult != Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"STEP 8 | vkQueueSubmit failed. Vulkan result: {submitResult}. " +
                    $"This is an unrecoverable rendering error."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Vulkan vkQueueSubmit failed. Vulkan result: {submitResult}"
                );
            }

            logger.Trace(
                LogCategory,
                LogContext,
                "STEP 8 | Command buffer submitted to graphics queue successfully."
            );

            // ════════════════════════════════════════════════════════════════
            // STEP 9 — PRESENT THE RENDERED IMAGE
            // ════════════════════════════════════════════════════════════════
            // ═══ Request that the presentation engine display the rendered image
            // ═══ identified by imageIndex. The present engine will not begin
            // ═══ reading the image until renderFinishedSemaphore is signaled,
            // ═══ which is guaranteed to happen after STEP 8 completes on the GPU.
            // ═══
            // ═══ VK_ERROR_OUT_OF_DATE_KHR — the surface has changed (e.g. resize)
            // ═══ and the swapchain can no longer be used for presentation.
            // ═══ The swapchain manager will handle recreation next frame.
            // ═══
            // ═══ VK_SUBOPTIMAL_KHR — the swapchain is still usable but not ideal.
            // ═══ Treat as recoverable; recreation will be scheduled next frame.
            logger.Trace(
                LogCategory,
                LogContext,
                $"STEP 9 | Presenting image to presentation queue. ImageIndex: {imageIndex}"
            );

            // ═══ Capture the swapchain handle and renderFinishedSemaphore into
            // ═══ locals for stable pointer addressing.
            SwapchainKHR swapchainHandle = activeSwapchain.Handle;
            Semaphore SyncRenderFinishedSemaphore = vkSynchronization.RenderFinishedSemaphore;

            PresentInfoKHR presentInfo = new()
            {
                SType = StructureType.PresentInfoKhr,

                // ═══ Wait until rendering is complete before presenting
                WaitSemaphoreCount = 1,
                PWaitSemaphores    = &SyncRenderFinishedSemaphore,

                // ═══ Present exactly one swapchain image
                SwapchainCount = 1,
                PSwapchains    = &swapchainHandle,
                PImageIndices  = &imageIndex,

                // ═══ PResults is null — a single-swapchain submission does not
                // ═══ need per-swapchain result codes; the return value is sufficient.
                PResults = null
            };

            Result presentResult = khrSwapchain.QueuePresent(presentQueue, &presentInfo);

            if (presentResult == Result.ErrorOutOfDateKhr)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    "STEP 9 | vkQueuePresentKHR returned VK_ERROR_OUT_OF_DATE_KHR. " +
                    "Swapchain is no longer compatible after presentation. " +
                    "Swapchain will be recreated on next frame entry."
                );

                return;
            }

            if (presentResult == Result.SuboptimalKhr)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    "STEP 9 | vkQueuePresentKHR returned VK_SUBOPTIMAL_KHR. " +
                    "Presentation succeeded but swapchain is suboptimal. " +
                    "Swapchain will be recreated on next frame entry."
                );

                return;
            }

            // ════════════════════════════════════════════════════════════════
            // STEP 10 — LOG SUCCESSFUL FRAME COMPLETION
            // ════════════════════════════════════════════════════════════════
            // ═══ All ten steps completed without error. One frame has been
            // ═══ fully acquired, recorded, submitted, and presented.
            logger.Trace(
                LogCategory,
                LogContext,
                $"STEP 10 | Frame completed successfully. " +
                $"ImageIndex: {imageIndex} | " +
                $"Extent: {swapchainExtent.Width}×{swapchainExtent.Height}"
            );
        }

        // ════════════════════════════════════════════════════════════
        // FUTURE RENDERING FEATURES
        // ════════════════════════════════════════════════════════════
        // ═══ Multiple frames in flight
        // ═══ Descriptor set layouts
        // ═══ Descriptor pools
        // ═══ Descriptor sets
        // ═══ Uniform buffers
        // ═══ Texture sampling
        // ═══ Push constants
        // ═══ Dynamic rendering
        // ═══ Depth buffering
        // ═══ Index buffers
        // ═══ Instanced rendering
        // ═══ Frustum culling
        // ═══ Material system
        // ═══ PBR shading
        // ═══ Shadow mapping
        // ═══ Deferred rendering
        // ═══ HDR rendering
        // ═══ Post-processing pipeline
        // ═══ Multi-threaded command recording
        // ════════════════════════════════════════════════════════════
    }
}
