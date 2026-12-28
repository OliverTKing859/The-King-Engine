namespace TKingEngine.Internal.Core.Time.Timing
{
    /// <summary>
    ///     🤝 <b>Variable-step timing contract</b> exposing real-time and scaled frame timing metrics.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🏛️ Provides frame-based delta measurements for variable-rate updates and non-deterministic visual logic.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related contracts:</i>
    ///         <seealso cref="IFixedTime"/>
    ///         <seealso cref="IFrameTime"/>
    ///     </para>
    /// </remarks>
    public interface IVariableTime
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⏳ Current frame delta time after engine timing adjustments.</summary>
        double DeltaTime { get; }

        /// <summary>⌛ Unscaled real-world delta time for the current frame in seconds.</summary>
        double UnscaledDeltaTime { get; }

        /// <summary>⌛ Total elapsed engine time in seconds.</summary>
        double TotalTime { get; }
    }
}
