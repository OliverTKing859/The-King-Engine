namespace TKingEngine.Abstractions.Engine.Core.Runtime.Cycle
{
    /// <summary>
    ///     Defines a module that supports build-time
    ///     initialization during engine startup.
    /// </summary>
    public interface IBuildableModule
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Builds the internal state, services,
        ///     and runtime resources of the module.
        /// </summary>
        void Build();
    }
}
