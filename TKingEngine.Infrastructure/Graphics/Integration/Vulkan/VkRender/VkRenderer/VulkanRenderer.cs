using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;

using TKingEngine.Mathematics.Albredo;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VKSwapchain.VkFrameBuffer;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VKSwapchain.VkSwapchain;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VKSwapchain.VkSwapchainManager;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkCommand.VkCommandBuffer;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkCommand.VkCommandRecorder;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkPasses.VkRenderPass;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkPipeline.VkGraphicsPipeline;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkBuffer;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkDescriptor;
using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkSynchronization;

using TKingEngine.Neutral.Graphics.Binding.Buffer;
using TKingEngine.Neutral.Graphics.Commands.Draw;
using TKingEngine.Neutral.Graphics.Commands.Submission;
using TKingEngine.Neutral.Graphics.Pipeline;
using TKingEngine.Neutral.Graphics.Resources;
using TKingEngine.Neutral.Graphics.Shader.Pipeline.State;

using Semaphore = Silk.NET.Vulkan.Semaphore;
using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkRender.VkRenderer
{
    /// <summary>
    ///     Executes the Vulkan frame lifecycle for the active presenter and graphics submission.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="VulkanRenderer"/> acts as the backend execution component,
    ///         executing the sequential <i>Acquire → Record → Submit → Present</i> workflow.
    ///     </para>
    ///     <para>
    ///         This class does not directly own low-level Vulkan resources. All GPU handles (such as swapchain,
    ///         render pass, framebuffers, command buffers, and synchronization primitives) are injected at construction time
    ///         and managed by their respective dedicated owner components.
    ///     </para>
    ///     <para>
    ///         The primary submission execution loop in <see cref="Execute"/> executes the following sequential stages:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="VulkanSwapchainManager.EnsureSwapchain"/></term>
    ///                 <description>⛓️ <i>Validates swapchain state and guards against window minimization.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanSynchronization.WaitForFrameFence"/></term>
    ///                 <description>🚧 <i>Blocks CPU execution until the previous frame's GPU work completes.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="KhrSwapchain.AcquireNextImage"/></term>
    ///                 <description>⛓️ <i>Acquires the next available swapchain image index.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanSynchronization.ResetFrameFence"/></term>
    ///                 <description>🚧 <i>Resets the in-flight fence for GPU signaling.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanCommandBuffer.Reset"/></term>
    ///                 <description>📦 <i>Resets the frame's primary command buffer.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanCommandBuffer.Begin"/></term>
    ///                 <description>📦 <i>Begins recording state on the command buffer.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanCommandRecorder.BeginRenderPass"/></term>
    ///                 <description>🛣️ <i>Begins render pass recording and sets frame viewport and scissor bounds.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Vk.CmdBindPipeline"/></term>
    ///                 <description>🐍 <i>Binds the active graphics pipeline.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Vk.CmdBindVertexBuffers"/></term>
    ///                 <description>📦 <i>Binds geometry vertex buffers from the active demo geometry resource.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Vk.CmdDraw"/></term>
    ///                 <description>🎲 <i>Issues GPU draw calls for the active demo geometry.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanCommandRecorder.EndRenderPass"/></term>
    ///                 <description>🛣️ <i>Ends render pass command recording. Attachment layout transitions are handled by Vulkan render pass dependencies.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="VulkanCommandBuffer.End"/></term>
    ///                 <description>📦 <i>Finalizes command buffer recording into an executable state.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Vk.QueueSubmit"/></term>
    ///                 <description>🎯 <i>Submits recorded command buffers to the graphics queue with semaphores.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="KhrSwapchain.QueuePresent"/></term>
    ///                 <description>⛓️ <i>Presents the rendered image to the presentation queue.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         ⚠️ <b>Main Thread Only:</b> Execute must be called from the engine rendering thread that owns the Vulkan device and presentation context.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="VulkanSwapchainManager"/>
    ///         <seealso cref="VulkanCommandBuffer"/>
    ///         <seealso cref="VulkanCommandRecorder"/>
    ///         <seealso cref="VulkanSynchronization"/>
    ///         <seealso cref="VulkanGraphicsPipeline"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanRenderer
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     _logger;

        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;

        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "Renderer";

        /// <summary>🛠️ <i>Silk.NET Vulkan API entry point for direct queue submission calls.</i></summary>
        private readonly Vk                     _vkApi;

        /// <summary>🔌 <i>Logical device required for image acquisition and queue execution.</i></summary>
        private readonly VkDeviceHandle _vkDevice;

        /// <summary>🔄️ <i>Synchronization manager owning frame semaphores and fences.</i></summary>
        private readonly VulkanSynchronization _vkSynchronization;

        /// <summary>🔄️ <i>The renderer uses a multi-frame-in-flight model where currentFrame selects synchronization resources for the active frame.</i></summary>
        private int                            _currentFrame = 0;

        /// <summary>🎯 <i>Graphics queue accepting command buffer submissions.</i></summary>
        private readonly Queue _graphicsQueue;

        /// <summary>🎯 <i>Presentation queue receiving rendered images.</i></summary>
        private readonly Queue _presentQueue;

        /// <summary>🗃️ <i>VK_KHR_swapchain extension wrapper for image acquisition and presentation.</i></summary>
        private readonly KhrSwapchain           _khrSwapchain;

        /// <summary>⛓️ <i>Swapchain manager handling swapchain lifecycle, extent, and framebuffers.</i></summary>
        private readonly VulkanSwapchainManager _vkSwapchainManager;

        /// <summary>📦 <i>Primary command buffer wrapper managing per-frame recording state.</i></summary>
        private readonly VulkanCommandBuffer   _vkCommandBuffer;

        /// <summary>📹 <i>Stateless recorder emitting render commands into command buffers.</i></summary>
        private readonly VulkanCommandRecorder _vkCommandRecorder;

        /// <summary>🐍 <i>Graphics pipeline encapsulating shaders, rasterization, and pipeline state.</i></summary>
        private readonly Func<GraphicsVertexLayout, RenderPass, GraphicsPipelineDescription, GraphicsPolygonMode, GraphicsPrimitiveTopology, VulkanGraphicsPipeline> _pipelineResolver;
        private          VulkanDescriptorManager?                                                                                                                    _descriptorManager;
        private readonly ulong?[]                                                                                                                                    _submittedFrameIds = new ulong?[VulkanSynchronization.MaxFramesInFlight];
        private          Action<ulong>?                                                                                                                              _frameCompleted;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🚧 <i>Indefinite timeout value for fence CPU synchronization blocks.</i></summary>
        private const ulong FenceTimeoutInfinite        = ulong.MaxValue;

        /// <summary>⛓️ <i>Bounded timeout for swapchain acquisition so shutdown can interrupt Render.</i></summary>
        private const ulong ImageAcquireTimeoutNanoseconds = 16_000_000;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Initializes a new instance of the <see cref="VulkanRenderer"/> class with all required GPU services.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Stores references to injected Vulkan abstractions and device queues without taking direct lifetime ownership of underlying native handles.
        ///     </para>
        /// </remarks>
        /// <param name="vkApi">🛠️ <i>Silk.NET Vulkan API entry point used for unmanaged API execution.</i></param>
        /// <param name="vkDevice">🔌 <i>Logical device reference used for image acquisition and execution commands.</i></param>
        /// <param name="graphicsQueue">🎯 <i>Graphics queue handle receiving command buffer submissions.</i></param>
        /// <param name="presentQueue">🎯 <i>Presentation queue handle receiving swapchain present operations.</i></param>
        /// <param name="khrSwapchain">🗃️ <i>Silk.NET extension wrapper for swapchain acquisition and presentation.</i></param>
        /// <param name="vkSwapchainManager">⛓️ <i>Manager controlling swapchain lifecycle, render passes, and framebuffers.</i></param>
        /// <param name="vkCommandBuffer">📦 <i>Primary command buffer wrapper providing recording lifecycle calls.</i></param>
        /// <param name="vkCommandRecorder">📹 <i>Recorder helper executing raw Vulkan command recordings.</i></param>
        /// <param name="vkSynchronization">🔄️ <i>Synchronization manager providing semaphores and fences.</i></param>
        /// <param name="pipelineResolver">🐍 <i>Resolves the compiled pipeline matching each draw's vertex layout.</i></param>
        /// <param name="logger">🧠 <i>Logging service instance used for rendering diagnostic output.</i></param>
        public VulkanRenderer(
            Vk                                                                                                                                          vkApi,
            VkDeviceHandle                                                                                                                              vkDevice,
            Queue                                                                                                                                       graphicsQueue,
            Queue                                                                                                                                       presentQueue,
            KhrSwapchain                                                                                                                                khrSwapchain,
            VulkanSwapchainManager                                                                                                                      vkSwapchainManager,
            VulkanCommandBuffer                                                                                                                         vkCommandBuffer,
            VulkanCommandRecorder                                                                                                                       vkCommandRecorder,
            VulkanSynchronization                                                                                                                       vkSynchronization,
            Func<GraphicsVertexLayout, RenderPass, GraphicsPipelineDescription, GraphicsPolygonMode, GraphicsPrimitiveTopology, VulkanGraphicsPipeline> pipelineResolver,
            VulkanDescriptorManager                                                                                                                     descriptorManager,
            ILogger                                                                                                                                     logger
            )
        {
            this._vkApi              = vkApi;
            this._vkDevice           = vkDevice;
            this._graphicsQueue      = graphicsQueue;
            this._presentQueue       = presentQueue;
            this._khrSwapchain       = khrSwapchain;
            this._vkSwapchainManager = vkSwapchainManager;
            this._vkCommandBuffer    = vkCommandBuffer;
            this._vkCommandRecorder  = vkCommandRecorder;
            this._vkSynchronization  = vkSynchronization;
            this._pipelineResolver   = pipelineResolver;
            this._descriptorManager  = descriptorManager;
            this._logger             = logger;

            logger.Trace(
                LogCategory,
                LogContext,
                "Renderer initialized successfully."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════════════
        // PUBLIC FRAME LOOP
        // ════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🪄 Executes a complete single-frame Vulkan rendering cycle across all pipeline stages.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Performs CPU-GPU fence synchronization, image acquisition, command buffer recording, queue submission, and swapchain presentation.
        ///     </para>
        ///     <para>
        ///         The frame execution safely aborts early without throwing exceptions if the window is minimized or if the swapchain becomes out-of-date/suboptimal (<c>VK_ERROR_OUT_OF_DATE_KHR</c> or <c>VK_SUBOPTIMAL_KHR</c>).
        ///     </para>
        ///     <para>
        ///         🎯 <b>Main Thread Only</b>
        ///     </para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when queue submission fails or when swapchain state becomes internally inconsistent.
        /// </exception>
        public void Execute(GraphicsSubmission submission)
        {
            ArgumentNullException.ThrowIfNull(submission);
            VulkanDescriptorManager descriptorManager = _descriptorManager
                ?? throw new InvalidOperationException(
                    "The Vulkan descriptor manager is no longer attached to the renderer."
                    );
            long executeStart = Stopwatch.GetTimestamp();
            int diagnosticSlot = _currentFrame;
            // Guard all LogDiagnosticTiming call sites once so that $"..." stage
            // string arguments are never materialized at production log levels.
            bool traceEnabled = _logger.IsEnabled(LogCategory, LogLevel.Trace);
            long fenceStart = Stopwatch.GetTimestamp();
            _vkSynchronization.WaitForFrameFence(_currentFrame);
            if (traceEnabled)
                LogDiagnosticTiming(
                submission.FrameId,
                $"FenceWait slot={_currentFrame}",
                fenceStart
                );
            if (_submittedFrameIds[_currentFrame] is ulong completedFrameId)
            {
                _frameCompleted?.Invoke(completedFrameId);
                _submittedFrameIds[_currentFrame] = null;
            }
            long descriptorResetStart = Stopwatch.GetTimestamp();
            descriptorManager.Reset(_currentFrame);
            if (traceEnabled)
                LogDiagnosticTiming(
                submission.FrameId,
                "DescriptorReset",
                descriptorResetStart
                );

            if (!TryResolveActiveFrame(
                out VulkanSwapchain? activeSwapchain,
                out VulkanRenderPass? activeRenderPass,
                out VulkanFrameBuffer? activeFrameBuffer
                ))
            {
                _frameCompleted?.Invoke(submission.FrameId);

                return;
            }

            // ════════════════════════════════════════════════════════════════════════════════════
            // STEP 1 — WAIT FOR GPU COMPLETION (CPU–GPU FENCE)
            // ════════════════════════════════════════════════════════════════════════════════════
            _logger.Trace(
                LogCategory,
                LogContext,
                "STEP 1 | Waiting for in-flight fence — blocking until previous frame completes."
                );

            // ════════════════════════════════════════════════════════════════════════════════════
            // STEP 2 — ACQUIRE NEXT SWAPCHAIN IMAGE
            // ════════════════════════════════════════════════════════════════════════════════════
            _logger.Trace(
                LogCategory,
                LogContext,
                "STEP 2 | Acquiring next swapchain image."
                );

            // ═══ Capture the semaphore handle into a local variable so its
            // ═══ address can be passed via an unmanaged pointer to the Vulkan API.
            Semaphore imageAvailableSemaphore = _vkSynchronization.ImageAvailableSemaphores[_currentFrame];
            uint imageIndex;

            long acquireStart = Stopwatch.GetTimestamp();
            Result acquireResult = _khrSwapchain.AcquireNextImage(
                _vkDevice,
                activeSwapchain!.Handle,
                ImageAcquireTimeoutNanoseconds,
                imageAvailableSemaphore,
                // ═══ No fence on the acquire side — semaphore synchronization is used instead
                default,
                &imageIndex
                );
            if (traceEnabled)
                LogDiagnosticTiming(
                submission.FrameId,
                $"Acquire slot={diagnosticSlot}",
                acquireStart
                );
            _logger.Trace(
                LogCategory,
                LogContext,
                $"DIAGNOSTIC ACQUIRE | Timestamp={Stopwatch.GetTimestamp()} | FrameId={submission.FrameId} | Slot={diagnosticSlot} | " +
                $"ImageIndex={imageIndex} | Result={acquireResult} | " +
                $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}"
                );

            if (acquireResult == Result.Timeout)
            {
                _logger.Debug(
                    LogCategory,
                    LogContext,
                    $"STEP 2 | Swapchain image acquisition timed out. Skipping frame {submission.FrameId}."
                    );
                _frameCompleted?.Invoke(submission.FrameId);

                return;
            }

            if (acquireResult == Result.ErrorOutOfDateKhr)
            {
                _vkSwapchainManager.OnSwapchainInvalidated(
                    activeSwapchain.Extent.Width,
                    activeSwapchain.Extent.Height,
                    "AcquireOutOfDate"
                    );

                _logger.Warn(
                    LogCategory,
                    LogContext,
                    $"STEP 2 | vkAcquireNextImageKHR returned VK_ERROR_OUT_OF_DATE_KHR. " +
                    $"Swapchain is no longer compatible. Skipping frame — swapchain will be " +
                    $"recreated on next frame entry."
                    );

                _frameCompleted?.Invoke(submission.FrameId);

                return;
            }

            bool acquireSuboptimal = acquireResult == Result.SuboptimalKhr;

            if (acquireResult != Result.Success && !acquireSuboptimal)
            {
                _logger.Error(
                    LogCategory,
                    LogContext,
                    $"STEP 2 | vkAcquireNextImageKHR failed. Vulkan result: {acquireResult}."
                    );

                _frameCompleted?.Invoke(submission.FrameId);

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Vulkan vkAcquireNextImageKHR failed. " +
                    $"Vulkan result: {acquireResult}"
                    );
            }

            if (acquireSuboptimal)
            {
                _logger.Warn(
                    LogCategory,
                    LogContext,
                    "STEP 2 | vkAcquireNextImageKHR returned VK_SUBOPTIMAL_KHR. " +
                    "Rendering the acquired image before recreating the swapchain."
                    );
            }

            _logger.Trace(
                LogCategory,
                LogContext,
                $"STEP 2 | Swapchain image acquired successfully. ImageIndex: {imageIndex}"
                );

            // ════════════════════════════════════════════════════════════════════════════════════
            // STEP 3 — RESET THE IN-FLIGHT FENCE
            // ════════════════════════════════════════════════════════════════════════════════════
            _logger.Trace(
                LogCategory,
                LogContext,
                "STEP 3 | Resetting in-flight fence."
                );

            _vkSynchronization.ResetFrameFence(_currentFrame);

            // ════════════════════════════════════════════════════════════════════════════════════
            // STEP 4 — RESET THE COMMAND BUFFER
            // ════════════════════════════════════════════════════════════════════════════════════
            _logger.Trace(
                LogCategory,
                LogContext,
                "STEP 4 | Resetting command buffer."
                );

            long recordingStart = Stopwatch.GetTimestamp();
            _vkCommandBuffer.Reset(_currentFrame);

            // ════════════════════════════════════════════════════════════════════════════════════
            // STEP 5 — BEGIN COMMAND BUFFER RECORDING
            // ════════════════════════════════════════════════════════════════════════════════════
            _logger.Trace(
                LogCategory,
                LogContext,
                "STEP 5 | Beginning command buffer recording."
                );

            _vkCommandBuffer.Begin(_currentFrame);

            // ════════════════════════════════════════════════════════════════════════════════════
            // STEP 6 — RECORD RENDER PASS AND DRAW COMMANDS
            // ════════════════════════════════════════════════════════════════════════════════════
            _logger.Trace(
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
            CommandBuffer commandBufferHandle = _vkCommandBuffer.Handles[_currentFrame];
            RenderPass    renderPassHandle    = activeRenderPass!.Handle;
            Framebuffer   frameBufferHandle   = activeFrameBuffer!.Framebuffers[imageIndex];
            Extent2D      swapchainExtent     = activeSwapchain.Extent;

            _vkCommandRecorder.BeginRenderPass(
                commandBufferHandle,
                renderPassHandle,
                frameBufferHandle,
                swapchainExtent,
                clearValue
                );

            _vkCommandRecorder.SetViewport(
                commandBufferHandle,
                swapchainExtent
                );

            _vkCommandRecorder.SetScissor(
                commandBufferHandle,
                swapchainExtent
                );

            // Regular scene draws execute first (opaque geometry before transparent),
            // then scissored draws (UI overlays, particles) follow in submission order.
            foreach (GraphicsDrawCommand drawCommand in submission.Draws)
            {
                GraphicsBufferBinding binding = drawCommand.Geometry;

                VulkanBuffer vertexBuffer = binding.VertexBuffer as VulkanBuffer
                    ?? throw new InvalidOperationException(
                        "The draw command vertex buffer is not a Vulkan buffer."
                        );

                VulkanGraphicsPipeline pipeline = _pipelineResolver(
                    binding.VertexLayout, renderPassHandle, drawCommand.Pipeline,
                    drawCommand.PolygonMode, drawCommand.Topology
                    );
                _vkCommandRecorder.BindPipeline(commandBufferHandle, pipeline);
                VulkanTransformPushConstants transforms = new(
                    ToGpuMatrix(drawCommand.Model),
                    ToGpuMatrix(drawCommand.View),
                    ToGpuMatrix(drawCommand.Projection),
                    swapchainExtent.Width,
                    swapchainExtent.Height
                    );
                _vkCommandRecorder.PushConstants(
                    commandBufferHandle,
                    pipeline.Layout,
                    MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref transforms, 1))
                    );
                if (drawCommand.Resources is not null)
                {
                    _vkCommandRecorder.BindDescriptorSet(
                        commandBufferHandle,
                        pipeline.Layout,
                            descriptorManager.GetOrCreate(
                            _currentFrame,
                            drawCommand.Resources,
                            pipeline.ContractDescriptorSetLayout ?? descriptorManager.Layout
                            )
                        );
                }
                _vkCommandRecorder.BindVertexBuffer(commandBufferHandle, vertexBuffer);

                if (drawCommand.InstanceCount > 0)
                {
                    // Instanced marker quads: per-instance vertex fetch, procedural geometry.
                    _vkCommandRecorder.Draw(
                        commandBufferHandle,
                        drawCommand.VertexCount,
                        drawCommand.InstanceCount
                        );
                }

                else if (binding.IndexBuffer is VulkanBuffer indexBuffer && drawCommand.IndexCount > 0)
                {
                    _vkCommandRecorder.BindIndexBuffer(commandBufferHandle, indexBuffer);
                    _vkCommandRecorder.DrawIndexed(commandBufferHandle, drawCommand.IndexCount);
                }

                else
                {
                    _vkCommandRecorder.Draw(commandBufferHandle, drawCommand.VertexCount);
                }
            }

            foreach (GraphicsScissoredDrawCommand drawCommand in submission.ScissoredDraws)
            {
                GraphicsBufferBinding binding = drawCommand.Geometry;

                VulkanBuffer vertexBuffer = binding.VertexBuffer as VulkanBuffer
                    ?? throw new InvalidOperationException(
                        "The scissored draw command vertex buffer is not a Vulkan buffer."
                        );

                VulkanGraphicsPipeline pipeline = _pipelineResolver(
                    binding.VertexLayout, renderPassHandle, drawCommand.Pipeline,
                    GraphicsPolygonMode.Fill, GraphicsPrimitiveTopology.TriangleList
                    );
                _vkCommandRecorder.BindPipeline(commandBufferHandle, pipeline);

                if (drawCommand.Resources is not null)
                {
                    _vkCommandRecorder.BindDescriptorSet(
                        commandBufferHandle,
                        pipeline.Layout,
                            descriptorManager.GetOrCreate(
                            _currentFrame,
                            drawCommand.Resources,
                            pipeline.ContractDescriptorSetLayout ?? descriptorManager.Layout
                            )
                        );
                }

                _vkCommandRecorder.BindVertexBuffer(commandBufferHandle, vertexBuffer);

                GraphicsDrawRange range = drawCommand.Range;

                if (binding.IndexBuffer is VulkanBuffer indexBuffer)
                {
                    _vkCommandRecorder.BindIndexBuffer(commandBufferHandle, indexBuffer,
                        range.IndexFormat == GraphicsIndexFormat.UInt16
                            ? Silk.NET.Vulkan.IndexType.Uint16
                            : Silk.NET.Vulkan.IndexType.Uint32
                    );
                    _vkCommandRecorder.SetScissor(commandBufferHandle, new Rect2D
                    {
                        Offset = new Offset2D(range.Scissor.X, range.Scissor.Y),
                        Extent = new Extent2D(range.Scissor.Width, range.Scissor.Height)
                    }
                    );
                    _vkCommandRecorder.DrawIndexed(commandBufferHandle,
                        range.ElementCount,
                        range.IndexOffset,
                        range.VertexOffset
                    );
                }
            }

            // ════════════════════════════════════════════════════════════════════════════════════
            // END RENDER PASS
            // ════════════════════════════════════════════════════════════════════════════════════
            // ═══ End the render pass. At this point all colour attachment stores
            // ═══ are finalised and the image layout transitions to PresentSrcKhr
            // ═══ as specified in the render pass dependency chain.
            _vkCommandRecorder.EndRenderPass(commandBufferHandle);

            // ════════════════════════════════════════════════════════════════════════════════════
            // STEP 7 — END COMMAND BUFFER RECORDING
            // ════════════════════════════════════════════════════════════════════════════════════
            // ═══ Finalise the command buffer. After this call the buffer is
            // ═══ in the executable state and may be submitted to a queue.

            _logger.Trace(
                LogCategory,
                LogContext,
                "STEP 7 | Ending command buffer recording."
                );

            _vkCommandBuffer.End(_currentFrame);
            if (traceEnabled)
                LogDiagnosticTiming(
                submission.FrameId,
                $"Recording slot={diagnosticSlot}",
                recordingStart
                );

            // ════════════════════════════════════════════════════════════════════════════════════
            // STEP 8 — SUBMIT COMMAND BUFFER TO THE GRAPHICS QUEUE
            // ════════════════════════════════════════════════════════════════════════════════════
            _logger.Trace(
                LogCategory,
                LogContext,
                "STEP 8 | Submitting command buffer to graphics queue."
                );

            // ═══ Capture semaphore and fence handles into locals so that their
            // ═══ managed addresses are stable across the fixed pointer expressions.
            Semaphore waitSemaphore   = _vkSynchronization.ImageAvailableSemaphores[_currentFrame];
            Semaphore signalSemaphore = _vkSynchronization.RenderFinishedSemaphores[_currentFrame];
            Fence     inFlightFence   = _vkSynchronization.InFlightFences[_currentFrame];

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
            long submitStart = Stopwatch.GetTimestamp();
            Result submitResult = _vkApi.QueueSubmit(
                _graphicsQueue,
                submitCount: 1,
                &submitInfo,
                inFlightFence
                );

            if (submitResult != Result.Success)
            {
                _logger.Error(
                    LogCategory,
                    LogContext,
                    $"STEP 8 | vkQueueSubmit failed. Vulkan result: {submitResult}. " +
                    $"This is an unrecoverable rendering error."
                    );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Vulkan vkQueueSubmit failed. Vulkan result: {submitResult}"
                    );
            }

            if (traceEnabled)
                LogDiagnosticTiming(
                submission.FrameId,
                $"QueueSubmit slot={_currentFrame}",
                submitStart
                );

            _logger.Trace(
                LogCategory,
                LogContext,
                "STEP 8 | Command buffer submitted to graphics queue successfully."
                );
            _submittedFrameIds[diagnosticSlot] = submission.FrameId;

            // ════════════════════════════════════════════════════════════════════════════════════
            // STEP 9 — PRESENT THE RENDERED IMAGE
            // ════════════════════════════════════════════════════════════════════════════════════
            _logger.Trace(
                LogCategory,
                LogContext,
                $"STEP 9 | Presenting image to presentation queue. ImageIndex: {imageIndex}"
                );

            // ═══ Capture the swapchain handle and renderFinishedSemaphore into
            // ═══ locals for stable pointer addressing.
            SwapchainKHR swapchainHandle = activeSwapchain.Handle;
            Semaphore SyncRenderFinishedSemaphore = _vkSynchronization.RenderFinishedSemaphores[_currentFrame];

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

            long presentStart = Stopwatch.GetTimestamp();
            Result presentResult = _khrSwapchain.QueuePresent(_presentQueue, &presentInfo);
            if (traceEnabled)
                LogDiagnosticTiming(
                submission.FrameId,
                $"Present slot={_currentFrame}",
                presentStart
                );
            _logger.Trace(
                LogCategory,
                LogContext,
                $"DIAGNOSTIC PRESENT | Timestamp={Stopwatch.GetTimestamp()} | FrameId={submission.FrameId} | Slot={diagnosticSlot} | " +
                $"ImageIndex={imageIndex} | Result={presentResult} | " +
                $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}"
                );

            bool presentOutOfDate = presentResult == Result.ErrorOutOfDateKhr;
            bool presentSuboptimal = presentResult == Result.SuboptimalKhr;

            if (presentResult != Result.Success && !presentOutOfDate && !presentSuboptimal)
            {
                _logger.Error(
                    LogCategory,
                    LogContext,
                    $"STEP 9 | vkQueuePresentKHR failed. Vulkan result: {presentResult}."
                    );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Vulkan vkQueuePresentKHR failed. " +
                    $"Vulkan result: {presentResult}"
                    );
            }

            if (acquireSuboptimal || presentOutOfDate || presentSuboptimal)
            {
                string triggerSource = presentOutOfDate
                    ? "PresentOutOfDate"
                    : acquireSuboptimal && presentSuboptimal
                        ? "AcquireSuboptimal+PresentSuboptimal"
                        : presentSuboptimal
                            ? "PresentSuboptimal"
                            : "AcquireSuboptimal";
                _vkSwapchainManager.OnSwapchainInvalidated(
                    activeSwapchain.Extent.Width,
                    activeSwapchain.Extent.Height,
                    triggerSource
                    );
            }

            _currentFrame = (_currentFrame + 1) % VulkanSynchronization.MaxFramesInFlight;

            if (presentOutOfDate)
            {
                _logger.Warn(
                    LogCategory,
                    LogContext,
                    "STEP 9 | vkQueuePresentKHR returned VK_ERROR_OUT_OF_DATE_KHR. " +
                    "Swapchain is no longer compatible after presentation. " +
                    "Swapchain will be recreated on next frame entry."
                    );

                return;
            }

            if (presentSuboptimal)
            {
                _logger.Warn(
                    LogCategory,
                    LogContext,
                    "STEP 9 | vkQueuePresentKHR returned VK_SUBOPTIMAL_KHR. " +
                    "Presentation succeeded but swapchain is suboptimal. " +
                    "Swapchain will be recreated on next frame entry."
                    );

                return;
            }

            // ════════════════════════════════════════════════════════════════════════════════════
            // STEP 10 — LOG SUCCESSFUL FRAME COMPLETION
            // ════════════════════════════════════════════════════════════════════════════════════
            _logger.Trace(
                LogCategory,
                LogContext,
                $"STEP 10 | Frame completed successfully. " +
                $"ImageIndex: {imageIndex} | " +
                $"Extent: {swapchainExtent.Width}×{swapchainExtent.Height}"
                );
            if (traceEnabled)
                LogDiagnosticTiming(
                submission.FrameId,
                $"ExecuteTotal slot={diagnosticSlot}",
                executeStart
                );
        }

        public void BindFrameCompletionHandler(Action<ulong> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);
            if (_frameCompleted is not null)
                throw new InvalidOperationException(
                    "A frame completion handler is already bound."
                    );

            _frameCompleted = handler;
        }

        /// <summary>Detaches descriptor resources before their owner releases them.</summary>
        public void DetachDescriptorManager(VulkanDescriptorManager manager)
        {
            ArgumentNullException.ThrowIfNull(manager);
            if (!ReferenceEquals(_descriptorManager, manager))
                return;

            _descriptorManager = null;
        }

        private void LogDiagnosticTiming(
            ulong  frameId,
            string stage,
            long   start
            )
        {
            double milliseconds = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            _logger.Trace(
                LogCategory,
                LogContext,
                $"DIAGNOSTIC FRAME TIMING | FrameId={frameId} | Stage={stage} | DurationMs={milliseconds:F3} | " +
                $"Thread={Thread.CurrentThread.Name ?? "<unnamed>"} | ThreadId={Environment.CurrentManagedThreadId}"
                );
        }

        private static Mat4x4 ToGpuMatrix(Mat4x4<float> matrix)
            => new(
                float.CreateChecked(matrix.M11), float.CreateChecked(matrix.M12), float.CreateChecked(matrix.M13), float.CreateChecked(matrix.M14),
                float.CreateChecked(matrix.M21), float.CreateChecked(matrix.M22), float.CreateChecked(matrix.M23), float.CreateChecked(matrix.M24),
                float.CreateChecked(matrix.M31), float.CreateChecked(matrix.M32), float.CreateChecked(matrix.M33), float.CreateChecked(matrix.M34),
                float.CreateChecked(matrix.M41), float.CreateChecked(matrix.M42), float.CreateChecked(matrix.M43), float.CreateChecked(matrix.M44)
                );

        private bool TryResolveActiveFrame(
            [NotNullWhen(true)] out VulkanSwapchain? activeSwapchain,
            [NotNullWhen(true)] out VulkanRenderPass? activeRenderPass,
            [NotNullWhen(true)] out VulkanFrameBuffer? activeFrameBuffer
            )
        {
            if (!_vkSwapchainManager.EnsureSwapchain())
            {
                _logger.Trace(
                    LogCategory,
                    LogContext,
                    "Submission execution skipped — swapchain not ready (window minimized or swapchain invalid)."
                    );

                activeSwapchain = null;
                activeRenderPass = null;
                activeFrameBuffer = null;

                return false;
            }

            activeSwapchain = _vkSwapchainManager.Swapchain
                ?? throw new InvalidOperationException(
                    "EnsureSwapchain() returned true but Swapchain is null. This indicates an internal engine state inconsistency."
                    );

            activeRenderPass = activeSwapchain.RenderPass
                ?? throw new InvalidOperationException(
                    "EnsureSwapchain() returned true but RenderPass is null. This indicates an internal engine state inconsistency."
                    );

            activeFrameBuffer = activeSwapchain.FrameBuffer
                ?? throw new InvalidOperationException(
                    "EnsureSwapchain() returned true but FrameBuffer is null. This indicates an internal engine state inconsistency."
                    );

            return true;
        }
    }
}
