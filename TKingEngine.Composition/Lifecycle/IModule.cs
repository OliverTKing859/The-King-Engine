namespace TKingEngine.Composition.Lifecycle
{
    /// <summary>
    ///     ⚙️ Base contract for all lifecycle-managed engine modules.
    /// </summary>
    public interface IModule
    {
        /// <summary>
        ///     Gets the unique human-readable name of the module.
        /// </summary>
        string Name { get; }
    }
}
