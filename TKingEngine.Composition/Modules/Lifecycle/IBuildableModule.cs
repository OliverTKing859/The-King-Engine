namespace TKingEngine.Composition.Modules.Lifecycle
{
    /// <summary>
    ///     🤝 Defines a module that supports <b>build-time initialization</b>
    ///     during Phase 1 of the engine startup lifecycle.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <b>build phase</b> is executed early in the lifecycle and is responsible
    ///         for allocating internal structures, initializing core state,
    ///         and preparing module-owned resources.
    ///     </para>
    ///     <para>
    ///         ⚠️ No external dependencies should be required or accessed at this stage.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IModule"/>
    ///         <seealso cref="IConfigurableModule"/>
    ///     </para>
    /// </remarks>
    public interface IBuildableModule
    {
        /// <summary>
        ///     🏗️ Builds internal module state and prepares module-owned resources
        ///     required for later lifecycle phases.
        /// </summary>
        /// <remarks>
        ///     The build phase should avoid resolving external dependencies.
        ///     Dependency access becomes available during later lifecycle stages.
        /// </remarks>
        void Build();
    }
}
