namespace TKingEngine.Composition.Lifecycle
{
    /// <summary>
    ///     ⚙️ Defines a module that supports build-time initialization
    ///     during the engine startup sequence.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The build phase is executed early in the lifecycle and is responsible
    ///         for allocating internal structures, initializing core state,
    ///         and preparing module-owned resources.
    ///     </para>
    ///     
    ///     <para>
    ///         No external dependencies should be required at this stage.
    ///     </para>
    /// </remarks>
    public interface IBuildableModule
    {
        /// <summary>
        ///     ⚙️ Builds the internal state and allocates module resources.
        /// </summary>
        void Build();
    }
}
