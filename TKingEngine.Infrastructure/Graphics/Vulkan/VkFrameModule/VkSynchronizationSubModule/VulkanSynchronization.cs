using Silk.NET.Vulkan;

using System;

using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.VkFrameModule.VkSynchronizationSubModule
{
    /// <summary>
    /// Creates and manages the native Vulkan synchronization primitives (<c>VkSemaphore</c>, <c>VkFence</c>)
    /// required for a single-frame rendering loop.
    /// <para>
    /// Owns and controls the lifetime of three synchronization objects:
    /// </para>
    /// <list type="bullet">
    ///   <item>
    ///     <description>
    ///       <c>imageAvailableSemaphore</c> — signals that the swapchain has acquired an image
    ///       and it is safe to begin rendering into it.
    ///     </description>
    ///   </item>
    ///   <item>
    ///     <description>
    ///       <c>renderFinishedSemaphore</c> — signals that all rendering commands have completed
    ///       and the image is ready to be presented.
    ///     </description>
    ///   </item>
    ///   <item>
    ///     <description>
    ///       <c>inFlightFence</c> — a CPU–GPU fence that prevents the CPU from submitting a new
    ///       frame while the GPU is still processing the previous one. Created in the signaled
    ///       state so that the very first frame does not stall on startup.
    ///     </description>
    ///   </item>
    /// </list>
    /// <para>
    /// This class owns ONLY synchronization resources.
    /// Rendering logic, queue submission, presentation, and swapchain management
    /// are handled externally and must not be placed here.
    /// </para>
    /// <para>
    /// Designed for single-frame-in-flight operation. Expand to an array of per-frame
    /// primitives when implementing multi-frame-in-flight support.
    /// </para>
    /// </summary>
    public sealed unsafe class VulkanSynchronization : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "Synchronization";

        // ═══ Silk.NET Vulkan API reference
        private readonly Vk     vkApi;
        // ═══ Logical device on which all synchronization objects are created
        private readonly Device vkDevice;

        // ═══ Disposal guard — prevents double-free of Vulkan handles
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the native <c>VkSemaphore</c> that is signaled by the presentation engine
        /// when a swapchain image has been acquired and is ready for rendering.
        /// <para>
        /// Pass this semaphore as a wait semaphore during queue submission so that
        /// rendering commands do not begin until the image is available.
        /// </para>
        /// Valid until <see cref="Dispose"/> is called.
        /// </summary>
        public Semaphore ImageAvailableSemaphore { get; private set; }

        /// <summary>
        /// Gets the native <c>VkSemaphore</c> that is signaled when all submitted
        /// rendering commands have finished executing on the GPU.
        /// <para>
        /// Pass this semaphore as a signal semaphore during queue submission and as a
        /// wait semaphore during presentation so that the image is not presented before
        /// rendering is complete.
        /// </para>
        /// Valid until <see cref="Dispose"/> is called.
        /// </summary>
        public Semaphore RenderFinishedSemaphore { get; private set; }

        /// <summary>
        /// Gets the native <c>VkFence</c> used to block the CPU until the GPU has
        /// finished processing the current frame.
        /// <para>
        /// The fence is created in the signaled state (<see cref="FenceCreateFlags.SignaledBit"/>)
        /// so that the first call to <see cref="WaitForFrameFence"/> returns immediately
        /// without stalling on startup.
        /// </para>
        /// Valid until <see cref="Dispose"/> is called.
        /// </summary>
        public Fence     InFlightFence           { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of <see cref="VulkanSynchronization"/> and
        /// creates all required Vulkan synchronization primitives.
        /// <para>
        /// All three objects (<c>imageAvailableSemaphore</c>, <c>renderFinishedSemaphore</c>,
        /// and <c>inFlightFence</c>) are created immediately during construction.
        /// If any creation step fails, an <see cref="InvalidOperationException"/> is thrown
        /// and previously created objects are left to the caller to clean up via <see cref="Dispose"/>.
        /// </para>
        /// </summary>
        /// <param name="vkApi">
        /// The Silk.NET Vulkan API entry point used to issue all Vulkan commands.
        /// </param>
        /// <param name="vkDevice">
        /// The logical Vulkan device on which the synchronization objects are created.
        /// </param>
        /// <param name="logger">
        /// The engine logger used for diagnostic and error output.
        /// </param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when creation of any synchronization primitive fails.
        /// </exception>
        public VulkanSynchronization(
            Vk      vkApi,
            Device  vkDevice,
            ILogger logger
            )
        {
            this.vkApi    = vkApi;
            this.vkDevice = vkDevice;
            this.logger   = logger;

            CreateImageAvailableSemaphore();
            CreateRenderFinishedSemaphore();
            CreateInFlightFence();

            logger.Info(
                LogCategory,
                LogContext,
                "Vulkan synchronization primitives created successfully."
            );
        }

        // ════════════════════════════════════════════════════════════
        // FRAME FENCES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Blocks the calling CPU thread until the <see cref="InFlightFence"/> is signaled,
        /// indicating that the GPU has finished processing the previous frame.
        /// <para>
        /// Calls <c>vkWaitForFences</c> with a timeout of <see cref="ulong.MaxValue"/>,
        /// meaning the wait is indefinite. This is the standard pattern for single-frame-in-flight
        /// rendering loops where a bounded wait is not required.
        /// </para>
        /// <para>
        /// Must be called at the start of each frame before recording new commands,
        /// and before calling <see cref="ResetFrameFence"/>.
        /// </para>
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown when <c>vkWaitForFences</c> returns a non-success Vulkan result.
        /// </exception>
        public void WaitForFrameFence()
        {
            // ═══ Capture the fence handle to avoid repeated property access
            Fence inFlightFenceHandle = InFlightFence;

            // ═══ Wait indefinitely for the GPU to signal that the previous frame is complete.
            // ═══ waitAll = true ensures all fences in the array are awaited (only one here).
            Result result = vkApi.WaitForFences(
                vkDevice,
                fenceCount: 1,
                &inFlightFenceHandle,
                waitAll: true,
                timeout: ulong.MaxValue
            );

            if (result != Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"vkWaitForFences failed. Vulkan result: {result}"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Vulkan vkWaitForFences failed. Vulkan result: {result}"
                );
            }
        }

        /// <summary>
        /// Resets the <see cref="InFlightFence"/> to the unsignaled state so that it can
        /// be re-used as a submission fence for the current frame.
        /// <para>
        /// Calls <c>vkResetFences</c> on the in-flight fence. Must be called after
        /// <see cref="WaitForFrameFence"/> and before the next queue submission that
        /// signals this fence.
        /// </para>
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown when <c>vkResetFences</c> returns a non-success Vulkan result.
        /// </exception>
        public void ResetFrameFence()
        {
            // ═══ Capture the fence handle to avoid repeated property access
            Fence inFlightFenceHandle = InFlightFence;

            Result result = vkApi.ResetFences(
                vkDevice,
                fenceCount: 1,
                &inFlightFenceHandle
            );

            if (result != Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"vkResetFences failed. Vulkan result: {result}"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Vulkan vkResetFences failed. Vulkan result: {result}"
                );
            }
        }

        // ════════════════════════════════════════════════════════════
        // SEMAPHORE CREATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates the <c>VkSemaphore</c> used to signal image availability from the
        /// presentation engine to the rendering queue.
        /// <para>
        /// A plain <see cref="SemaphoreCreateInfo"/> with no flags is sufficient for a
        /// binary semaphore, which is the correct type for swapchain synchronization.
        /// </para>
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown when <c>vkCreateSemaphore</c> returns a non-success Vulkan result.
        /// </exception>
        private void CreateImageAvailableSemaphore()
        {
            // ════════════════════════════════════════════════════════════
            // STEP 1 — SEMAPHORE CREATE INFO
            // ════════════════════════════════════════════════════════════
            SemaphoreCreateInfo semaphoreCreateInfo = new()
            {
                // ═══ Required structure type identifier
                SType = StructureType.SemaphoreCreateInfo,

                // ═══ No flags required for a standard binary semaphore
                Flags = SemaphoreCreateFlags.None
            };

            // ════════════════════════════════════════════════════════════
            // STEP 2 — CREATE THE SEMAPHORE
            // ════════════════════════════════════════════════════════════
            Semaphore imageAvailableSemaphore;
            Result result = vkApi.CreateSemaphore(
                vkDevice,
                &semaphoreCreateInfo,
                null,
                &imageAvailableSemaphore
            );

            if (result != Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Failed to create imageAvailableSemaphore. Vulkan result: {result}"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to create Vulkan imageAvailableSemaphore. Vulkan result: {result}"
                );
            }

            ImageAvailableSemaphore = imageAvailableSemaphore;

            logger.Debug(
                LogCategory,
                LogContext,
                "VkSemaphore created | Role: ImageAvailable"
            );
        }

        /// <summary>
        /// Creates the <c>VkSemaphore</c> used to signal that rendering commands have
        /// completed and the swapchain image is ready to be presented.
        /// <para>
        /// This semaphore is signaled by the graphics queue after command buffer execution
        /// and consumed by the presentation engine as a wait semaphore.
        /// </para>
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown when <c>vkCreateSemaphore</c> returns a non-success Vulkan result.
        /// </exception>
        private void CreateRenderFinishedSemaphore()
        {

            // ════════════════════════════════════════════════════════════
            // STEP 1 — SEMAPHORE CREATE INFO
            // ════════════════════════════════════════════════════════════
            SemaphoreCreateInfo semaphoreCreateInfo = new()
            {
                // ═══ Required structure type identifier
                SType = StructureType.SemaphoreCreateInfo,

                // ═══ No flags required for a standard binary semaphore
                Flags = SemaphoreCreateFlags.None
            };

            // ════════════════════════════════════════════════════════════
            // STEP 2 — CREATE THE SEMAPHORE
            // ════════════════════════════════════════════════════════════
            Semaphore renderFinishedSemaphore;

            Result result = vkApi.CreateSemaphore(
                vkDevice,
                &semaphoreCreateInfo,
                null,
                &renderFinishedSemaphore
            );

            if (result != Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Failed to create renderFinishedSemaphore. Vulkan result: {result}"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to create Vulkan renderFinishedSemaphore. Vulkan result: {result}"
                );
            }

            RenderFinishedSemaphore = renderFinishedSemaphore;

            logger.Debug(
                LogCategory,
                LogContext,
                "VkSemaphore created | Role: RenderFinished"
            );
        }

        // ════════════════════════════════════════════════════════════
        // FENCE CREATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates the <c>VkFence</c> used to synchronize the CPU with GPU frame completion.
        /// <para>
        /// The fence is created with <see cref="FenceCreateFlags.SignaledBit"/> so that the
        /// very first call to <see cref="WaitForFrameFence"/> returns immediately without
        /// blocking. Without this flag, the first frame would wait forever on an unsignaled fence.
        /// </para>
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown when <c>vkCreateFence</c> returns a non-success Vulkan result.
        /// </exception>
        private void CreateInFlightFence()
        {
            // ════════════════════════════════════════════════════════════
            // STEP 1 — FENCE CREATE INFO
            // ════════════════════════════════════════════════════════════
            FenceCreateInfo fenceCreateInfo = new()
            {
                // ═══ Required structure type identifier
                SType = StructureType.FenceCreateInfo,

                // ═══ Start in the signaled state so the first frame does not stall
                Flags = FenceCreateFlags.SignaledBit
            };

            // ════════════════════════════════════════════════════════════
            // STEP 2 — CREATE THE FENCE
            // ════════════════════════════════════════════════════════════
            Fence inFlightFence;

            Result result = vkApi.CreateFence(
                vkDevice,
                &fenceCreateInfo,
                null,
                &inFlightFence
            );

            if (result != Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Failed to create inFlightFence. Vulkan result: {result}"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Failed to create Vulkan inFlightFence. Vulkan result: {result}"
                );
            }

            InFlightFence = inFlightFence;

            logger.Debug(
                LogCategory,
                LogContext,
                "VkFence created | Role: InFlight | InitialState: Signaled"
            );
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Destroys all owned Vulkan synchronization primitives in reverse creation order:
        /// <list type="number">
        ///   <item><description><c>inFlightFence</c></description></item>
        ///   <item><description><c>renderFinishedSemaphore</c></description></item>
        ///   <item><description><c>imageAvailableSemaphore</c></description></item>
        /// </list>
        /// All handles are reset to <c>default</c> after destruction so that callers can
        /// detect the invalid state. Safe to call multiple times.
        /// </summary>
        public void Dispose()
        {
            if (isDisposed)
                return;

            // ════════════════════════════════════════════════════════════
            // STEP 1 — DESTROY IN-FLIGHT FENCE
            // ════════════════════════════════════════════════════════════
            // ═══ Destroy the fence only when the handle is valid
            if (InFlightFence.Handle != 0)
            {
                vkApi.DestroyFence(
                    vkDevice,
                    InFlightFence,
                    null
                );

                // ═══ Reset handle to zero so callers can detect the invalid state
                InFlightFence = default;
            }

            // ════════════════════════════════════════════════════════════
            // STEP 2 — DESTROY RENDER FINISHED SEMAPHORE
            // ════════════════════════════════════════════════════════════
            if (RenderFinishedSemaphore.Handle != 0)
            {
                vkApi.DestroySemaphore(
                    vkDevice,
                    RenderFinishedSemaphore,
                    null
                );

                RenderFinishedSemaphore = default;
            }

            // ════════════════════════════════════════════════════════════
            // STEP 3 — DESTROY IMAGE AVAILABLE SEMAPHORE
            // ════════════════════════════════════════════════════════════
            if (ImageAvailableSemaphore.Handle != 0)
            {
                vkApi.DestroySemaphore(
                    vkDevice,
                    ImageAvailableSemaphore,
                    null
                );

                ImageAvailableSemaphore = default;
            }

            isDisposed = true;

            logger.Debug(
                LogCategory,
                LogContext,
                "Destroyed Vulkan synchronization primitives (Fence, RenderFinishedSemaphore, ImageAvailableSemaphore)."
            );
        }
    }
}
