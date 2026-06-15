using TKingEngine.Abstractions.Engine.Core.Frame;

namespace TKingEngine.Core.Engine.Frame
{
    /// <summary>
    ///     Default engine-level implementation of <see cref="IFrameLifecycle"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Maintains a monotonically increasing <c>FrameId</c> and packages it
    ///         together with the caller-supplied <c>DeltaTime</c> into an immutable
    ///         <see cref="FrameContext"/> at the start of every frame.
    ///     </para>
    ///     <para>
    ///         This class has no graphics dependencies and no knowledge of any
    ///         rendering backend. It is safe to use from any layer above
    ///         <c>TKingEngine.Core</c>.
    ///     </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Core</c> → <c>TKingEngine.Abstractions</c>.
    ///     </para>
    /// </remarks>
    public sealed class EngineFrameLifecycle : IFrameLifecycle
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Incremented at the start of every frame; starts at 0 so that
        // ═══ the first BeginFrame() call produces FrameId = 1.
        private ulong frameId;

        // ════════════════════════════════════════════════════════════════════
        // IFrameLifecycle
        // ════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public FrameContext BeginFrame(float deltaTime)
        {
            frameId++;

            return new FrameContext
            {
                FrameId = frameId,
                DeltaTime = deltaTime
            };
        }

        /// <inheritdoc />
        public void EndFrame()
        {
            // ═══ Reserved for future per-frame cleanup or diagnostic hooks.
        }
    }
}
