namespace TKingEngine.Abstractions.Engine.Core.Features
{
    /// <summary>
    ///     Defines the base contract for all engine modules inside the TKingEngine.
    /// </summary>
    /// <remarks>
    ///     Engine modules are used to represent isolated runtime systems
    ///     such as rendering, input, audio, physics, or resource management.
    /// </remarks>
    public interface IEngineFeatures
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Gets the unique display name of the engine module.
        /// </summary>
        string Name { get; }
    }
}
