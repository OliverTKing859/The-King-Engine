namespace TKingEngine.Internal.Core.Lifecycle.Cycles
{
    /// <summary>
    ///     🤝 <b>Lifecycle contract</b> for components requiring deterministic fixed-step runtime updates.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Defines the fixed simulation phase within the engine's execution loop.
    ///     </para>
    ///     <para>
    ///         Implementations execute zero or more times per rendered frame using a constant
    ///         simulation time step. Intended for deterministic systems such as physics,
    ///         collision detection, or other simulation logic that must remain independent
    ///         of the rendering frame rate.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IInitializable"/>
    ///         <seealso cref="IPreTickable"/>
    ///         <seealso cref="ITickable"/>
    ///         <seealso cref="IPostTickable"/>
    ///     </para>
    /// </remarks>
    public interface IFixedTickable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIXED-TICK PROCESSING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⏱️ Updates component state using the provided fixed simulation time step.
        /// </summary>
        /// <param name="fixedDeltaTime">⌛ <i>The fixed simulation time step in seconds.</i></param>
        void FixedTick(double fixedDeltaTime);
    }
}
