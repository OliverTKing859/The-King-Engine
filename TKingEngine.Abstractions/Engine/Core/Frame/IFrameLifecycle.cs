namespace TKingEngine.Abstractions.Engine.Core.Frame
{
    /// <summary>
    /// Manages the engine-level frame lifecycle independently of any
    /// graphics or rendering API.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Implementations are responsible for maintaining the frame counter and
    /// producing a <see cref="FrameContext"/> snapshot at the start of each frame.
    /// </para>
    /// <para>
    /// This interface must remain free of any backend-specific concepts
    /// (Vulkan, OpenGL, swapchains, command buffers, etc.).
    /// </para>
    /// <para>
    /// Layer: <c>TKingEngine.Abstractions</c>.
    /// </para>
    /// </remarks>
    public interface IFrameLifecycle
    {
        // ════════════════════════════════════════════════════════════
        // FRAME LIFECYCLE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Begins a new engine frame, increments the internal frame counter,
        /// and returns an immutable <see cref="FrameContext"/> snapshot for
        /// the current frame.
        /// </summary>
        /// <param name="deltaTime">
        /// Elapsed render-frame time in seconds since the previous frame.
        /// </param>
        /// <returns>
        /// A <see cref="FrameContext"/> containing the current
        /// <see cref="FrameContext.FrameId"/> and <paramref name="deltaTime"/>.
        /// </returns>
        FrameContext BeginFrame(float deltaTime);

        /// <summary>
        /// Signals the end of the current frame.
        /// Reserved for future per-frame cleanup or diagnostic hooks.
        /// </summary>
        void EndFrame();
    }
}
 