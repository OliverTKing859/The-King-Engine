namespace TKingEngine.Internal.Core.Time.Timing
{
    /// <summary>
    ///     🤝 <b>Internal time controller contract</b> permitting host loops to push frame tick metrics and reset timing state.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🏛️ Exposes mutation control methods intended exclusively for driver loops to update time subsystems.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related contracts:</i>
    ///         <seealso cref="IVariableTime"/>
    ///         <seealso cref="IFixedTime"/>
    ///     </para>
    /// </remarks>
    public interface ITimeUpdater
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CONTROL METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📜 Advances frame time using unmanaged raw platform delta time and feeds simulation accumulators.</summary>
        /// <param name="rawDeltaTime">⌛ <i>Raw elapsed wall-clock time since the previous frame in seconds.</i></param>
        void BeginFrame(double rawDeltaTime);

        /// <summary>📜 Clears all accumulated tick time, frame counters, and public measurement history.</summary>
        void Reset();
    }
}
