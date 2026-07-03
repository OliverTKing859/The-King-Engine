namespace TKingEngine.Abstractions.Core.Frame
{
    /// <summary>
    ///     Controls the per-frame lifecycle: opens a frame, snapshots timing data,
    ///     produces a <see cref="FrameContext"/>, and closes the frame.
    /// </summary>
    public interface IFrameLifecycle
    {
        /// <summary>
        ///     Opens a new frame. Must be called exactly once at the start of each render tick.
        /// </summary>
        /// <param name="alpha">Fixed-step interpolation factor in [0, 1].</param>
        /// <returns>Immutable snapshot for the current frame.</returns>
        FrameContext BeginFrame(float alpha);

        /// <summary>
        ///     Closes the current frame. Reserved for future cleanup hooks.
        /// </summary>
        void EndFrame();
    }
}
