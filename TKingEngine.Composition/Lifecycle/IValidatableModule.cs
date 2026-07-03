namespace TKingEngine.Composition.Lifecycle
{
    /// <summary>
    ///     ⚙️ Defines a module that supports validation during engine startup.
    /// </summary>
    /// <remarks>
    ///     Validation ensures that module state, dependencies, and configuration
    ///     are consistent before activation or runtime execution.
    /// </remarks>
    public interface IValidatableModule
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     ⚙️ Validates module state and dependencies.
        /// </summary>
        void Validate();
    }
}
