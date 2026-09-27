namespace TKingEngine.Internal.Core.Lifecycle.Cycles
{
    /// <summary>
    ///     🤝 <b>Lifecycle contract</b> for components requiring post-update state synchronization or cleanup.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Represents the final tick phase executed after all primary <see cref="ITickable"/> updates complete for a frame.
    ///     </para>
    ///     <para>
    ///         Commonly used for late-frame state synchronization, dispatching accumulated events,
    ///         or performing per-frame structural cleanup before rendering.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IInitializable"/>
    ///         <seealso cref="IPreTickable"/>
    ///         <seealso cref="ITickable"/>
    ///         <seealso cref="IFixedTickable"/>
    ///     </para>
    /// </remarks>
    public interface IPostTickable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // POST-TICK PROCESSING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Executes cleanup or synchronization logic after the main tick pass finishes.
        /// </summary>
        /// <param name="delta">⌛ <i>The elapsed time in seconds since the previous frame.</i></param>
        void PostTick(double postDeltaTime);
    }
}
