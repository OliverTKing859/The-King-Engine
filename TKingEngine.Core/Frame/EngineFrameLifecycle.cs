using TKingEngine.Abstractions.Core.Frame;

namespace TKingEngine.Core.Frame
{
    /// <summary>
    ///     Engine-level <see cref="IFrameLifecycle"/> implementation.
    ///     Maintains the frame counter and measures wall-clock delta time.
    ///     Contains no graphics-API types.
    /// </summary>
    public sealed class EngineFrameLifecycle : IFrameLifecycle
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Monotonically increasing frame counter (1-based after first call)
        private ulong frameId;

        // ═══ Timestamp of the last BeginFrame call
        private DateTime lastFrameTime = DateTime.UtcNow;

        // ════════════════════════════════════════════════════════════
        // FRAME LIFECYCLE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public FrameContext BeginFrame(float alpha)
        {
            var now = DateTime.UtcNow;
            var deltaTime = (float)(now - lastFrameTime).TotalSeconds;
            lastFrameTime = now;

            return new FrameContext
            {
                FrameId   = ++frameId,
                DeltaTime = deltaTime,
                Alpha     = alpha,

                // Width/Height are owned by VulkanSwapchain — not tracked here.
                Width     = 0,
                Height    = 0
            };
        }

        /// <inheritdoc />
        public void EndFrame() { /* reserved for future frame-end hooks */ }
    }
}
