namespace TKingEngine.Composition.Modules.Lifecycle
{
    /// <summary>
    ///     🤝 Defines a module that supports <b>integrity validation</b>
    ///     during Phase 4 of the engine startup lifecycle.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Validation verifies that internal module state, required external dependencies,
    ///         and loaded configurations are fully consistent prior to activation.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IWireableModule"/>
    ///         <seealso cref="IActivatableModule"/>
    ///     </para>
    /// </remarks>
    public interface IValidatableModule
    {
        /// <summary>
        ///     ✅ Validates whether the module is ready for activation.
        /// </summary>
        /// <exception cref="System.Exception">Thrown when validation fails or required dependencies are missing.</exception>
        void Validate();
    }
}
