using Silk.NET.Vulkan;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.VkFrameModule.VkFrameContextSubModule
{
    /// <summary>
    /// Represents all per-frame Vulkan state required for rendering.
    /// </summary>
    /// <remarks>
    /// This structure is designed for future support of
    /// multiple frames in flight (FIFO GPU/CPU pipelining).
    /// <para>
    /// Each frame owns its own synchronization primitives,
    /// swapchain image index, and execution state.
    /// </para>
    /// </remarks>
    public class VulkanFrameContext
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // FRAME IDENTIFICATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Index of this frame in the frame-in-flight ring buffer.
        /// </summary>
        public int FrameIndex { get; init; }

        /// <summary>
        /// Index of the acquired swapchain image for this frame.
        /// </summary>
        public uint ImageIndex { get; set; }

        // ════════════════════════════════════════════════════════════
        // SYNCHRONIZATION (PER FRAME - FUTURE PROOF)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Fence used to wait for GPU completion of this frame.
        /// </summary>
        public Fence InFlightFence { get; set; }

        /// <summary>
        /// Semaphore signaled when swapchain image is available.
        /// </summary>
        public Semaphore ImageAvailableSemaphore { get; set; }

        /// <summary>
        /// Semaphore signaled when rendering is finished.
        /// </summary>
        public Semaphore RenderFinishedSemaphore { get; set; }

        // ════════════════════════════════════════════════════════════
        // STATE FLAGS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// True if this frame is currently in use by the GPU.
        /// </summary>
        public bool InFlight { get; set; }

        /// <summary>
        /// True if this frame was successfully acquired this tick.
        /// </summary>
        public bool ImageAcquired { get; set; }

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE HELPERS
        // ════════════════════════════════════════════════════════════
        public void MarkInFlight()
            => InFlight = true;

        public void Reset()
        {
            InFlight = false;
            ImageAcquired = false;
            ImageIndex = 0;
        }
    }
}
