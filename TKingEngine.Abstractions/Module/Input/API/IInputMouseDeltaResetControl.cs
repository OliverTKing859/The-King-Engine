namespace TKingEngine.Abstractions.Module.Input.API
{
    /// <summary>
    ///     🤝 Capability contract providing backend control for suppressing mouse movement delta calculations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Defines infrastructure-agnostic methods to reset or suppress mouse movement deltas across frame updates.
    ///         Used to prevent artificial movement spikes during cursor repositioning, warp operations, or window focus shifts.
    ///     </para>
    /// </remarks>
    public interface IInputMouseDeltaResetControl
    {
        // ════════════════════════════════════════════════════════════════════════════════════
        // DELTA RESET
        // ════════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Provides backend control for suppressing the next mouse movement delta calculation.
        /// </summary>
        void DeltaPositionReset();
    }
}
