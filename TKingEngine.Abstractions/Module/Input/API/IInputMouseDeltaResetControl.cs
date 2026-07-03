namespace TKingEngine.Abstractions.Module.Input.API
{
    /// <summary>
    ///     🎯 Backend capability contract for mouse delta suppression.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This interface is API-independent and engine-reusable.
    ///         It is NOT tied to Silk.NET or any infrastructure logic.
    ///     </para>
    ///     <para>
    ///         Consumed by: CursorModule, CameraModule (future).
    ///     </para>
    ///     <para>
    ///         Part of the PUBLIC <see cref="IInput"/> API surface.
    ///     </para>
    /// </remarks>
    public interface IInputMouseDeltaResetControl
    {
        // ════════════════════════════════════════════════════════════════
        // DELTA RESET
        // ════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Suppresses the next delta frame to prevent artificial
        ///     movement spikes after cursor repositioning or mode change.
        /// </summary>
        void DeltaPositionReset();
    }
}
