namespace TKingEngine.Internal.Core.Time.Timing
{
    /// <summary>
    ///     🤝 <b>Frame identification contract</b> tracking unique sequential frame indices across runtime execution.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🏛️ Supplies frame sequence identifiers used for caching, synchronization, and profiling across subsystems.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related contracts:</i>
    ///         <seealso cref="IVariableTime"/>
    ///     </para>
    /// </remarks>
    public interface IFrameTime
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🕰️ Monotonically increasing unique frame sequence identifier.</summary>
        ulong UpdateSequence { get; }
    }
}
