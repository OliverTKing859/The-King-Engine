namespace TKingEngine.Abstractions.Engine.Core.Modules
{
    /// <summary>
    ///     Base contract for all lifecycle-managed modules.
    /// </summary>
    public interface IModule
    {
        /// <summary>
        ///     Gets the unique display name of the engine module.
        /// </summary>
        string Name { get; }
    }
}
