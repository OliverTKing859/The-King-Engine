namespace TKingEngine.Composition.Lifecycle
{
    /// <summary>
    ///     ⚙️ Defines a module that supports configuration loading
    ///     during engine startup.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Configuration is typically loaded from runtime settings,
    ///         engine parameters, or external configuration sources.
    ///     </para>
    /// </remarks>
    public interface IConfigurableModule
    {
        /// <summary>
        ///     ⚙️ Applies configuration values and initializes runtime parameters.
        /// </summary>
        void Config();
    }
}
