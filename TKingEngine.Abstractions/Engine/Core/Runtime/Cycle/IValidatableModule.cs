namespace TKingEngine.Abstractions.Engine.Core.Runtime.Cycle
{
    /// <summary>
    ///     Defines a module that supports validation
    ///     during the engine startup process.
    /// </summary>
    public interface IValidatableModule
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Validates the module state, dependencies,
        ///     and runtime configuration.
        /// </summary>
        void Validate();
    }
}
