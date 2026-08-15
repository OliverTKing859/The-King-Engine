namespace TKingEngine.Abstractions.Module.Input.API
{
    /// <summary>
    ///     🤝 Provides control operations for runtime mouse input state.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Represents the control-side capability required by the input facade
    ///         to manipulate transient mouse state.
    ///     </para>
    ///     <para>
    ///         This abstraction intentionally exposes only operations that are
    ///         required by higher-level input services.
    ///     </para>
    /// </remarks>
    public interface IInputMouseReset
    {
        // ════════════════════════════════════════════════════════════════════════════════════
        // DELTA RESET
        // ════════════════════════════════════════════════════════════════════════════════════
        /// <summary>👋 Resets the accumulated mouse movement delta.</summary>
        void ResetDelta();
    }
}
