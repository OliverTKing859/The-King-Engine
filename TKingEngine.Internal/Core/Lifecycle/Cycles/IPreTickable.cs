namespace TKingEngine.Internal.Core.Lifecycle.Cycles
{
    /// <summary>
    ///     🤝 <b>Lifecycle contract</b> for components requiring early-stage frame preparation before main updates.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Represents the preliminary tick phase executed at the beginning of each runtime iteration in the loop.
    ///     </para>
    ///     <para>
    ///         Typically used for harvesting input states, resetting transient per-frame flags, or preparing data structures
    ///         before <see cref="ITickable"/> components process core game logic.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IInitializable"/>
    ///         <seealso cref="ITickable"/>
    ///         <seealso cref="IFixedTickable"/>
    ///         <seealso cref="IPostTickable"/>
    ///     </para>
    /// </remarks>
    public interface IPreTickable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PRE-TICK PROCESSING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Executes preliminary update logic prior to the primary tick pass.
        /// </summary>
        /// <param name="delta">⌛ <i>The elapsed time in seconds since the previous frame.</i></param>
        void PreTick(double preDeltaTime);
    }
}
