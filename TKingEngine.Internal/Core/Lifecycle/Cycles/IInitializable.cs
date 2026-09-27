namespace TKingEngine.Internal.Core.Lifecycle.Cycles
{
    /// <summary>
    ///     🤝 <b>Lifecycle contract</b> for engine components requiring explicit one-time startup initialization.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Represents the initial setup phase within the engine runtime lifecycle.
    ///     </para>
    ///     <para>
    ///         Implementations use this entry point to allocate required resources, prepare internal state,
    ///         and bind dependencies prior to entering active execution loops.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IPreTickable"/>
    ///         <seealso cref="ITickable"/>
    ///         <seealso cref="IPostTickable"/>
    ///     </para>
    /// </remarks>
    public interface IInitializable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // INITIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🟢 Performs one-time setup and allocates system resources required for execution.</summary>
        void Initialize();
    }
}
