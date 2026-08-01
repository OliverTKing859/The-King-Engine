namespace TKingEngine.Abstractions.Core.Frame
{
    /// <summary>
    ///     🤝 <b>Frame lifecycle contract</b> defining boundary methods to initiate and conclude frame execution ticks.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🏛️ Establishes the formal lifecycle control for snapshotting frame state and measuring temporal progression across render cycles.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related contracts:</i>
    ///         <seealso cref="FrameContext"/>
    ///     </para>
    /// </remarks>
    public interface IEngineFrameCycle
    {
        /// <summary>
        ///     📜 Opens a new frame cycle and constructs an immutable frame context snapshot.
        /// </summary>
        FrameContext BeginFrame();

        /// <summary>
        ///     📜 Concludes the current frame cycle and executes post-frame teardown hooks.
        /// </summary>
        void EndFrame();
    }
}
