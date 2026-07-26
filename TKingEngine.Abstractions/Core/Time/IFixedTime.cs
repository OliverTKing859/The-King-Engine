namespace TKingEngine.Abstractions.Core.Time
{
    /// <summary>
    ///     🤝 <b>Fixed-step simulation contract</b> providing deterministic timing metrics and tick accumulation for simulation loops.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🏛️ Decouples physical and gameplay logic ticks from variable rendering framerates to ensure deterministic progression.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related contracts:</i>
    ///         <seealso cref="ITime"/>
    ///         <seealso cref="ITimeUpdater"/>
    ///     </para>
    /// </remarks>
    public interface IFixedTime
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⏱️ Fixed simulation tick step duration in seconds.</summary>
        double FixedDeltaTime { get; }

        /// <summary>
        ///     📜 Consumes accumulated time and calculates the discrete simulation ticks ready for execution.
        /// </summary>
        int ConsumeFixedTicks();

        /// <summary>
        ///     📜 Computes the normalized interpolation fraction between two simulation ticks for visual smoothing.
        /// </summary>
        double GetInterpolationAlpha();
    }
}
