namespace TKingEngine.Internal.Core.Lifecycle.Cycles
{
    /// <summary>
    ///     🤝 <b>Lifecycle contract</b> for components requiring continuous variable-step runtime updates.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Defines the main per-frame update phase within the engine's primary execution loop.
    ///     </para>
    ///     <para>
    ///         Implementations contain time-dependent gameplay, dynamic state transitions, and core processing logic.
    ///         Heavy allocations and blocking operations should be avoided within this callback to prevent frame drops.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IInitializable"/>
    ///         <seealso cref="IPreTickable"/>
    ///         <seealso cref="IFixedTickable"/>
    ///         <seealso cref="IPostTickable"/>
    ///     </para>
    /// </remarks>
    public interface ITickable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // TICK PROCESSING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Updates component state using the provided variable frame delta time.
        /// </summary>
        /// <param name="deltaTime">⌛ <i>The elapsed time in seconds since the last frame update.</i></param>
        void Tick(double deltaTime);
    }
}
