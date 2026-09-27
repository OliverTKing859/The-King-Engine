namespace TKingEngine.API.Module.Config
{
    /// <summary>
    /// Public boundary for game/engine configuration contracts.
    /// </summary>
    /// <remarks>
    /// The contract intentionally contains no serialization, file-system, parser,
    /// writer, or runtime-state details. Concrete public contracts remain owned by
    /// the module or game that defines them. The existing <see cref="Core.Game.IGameConfiguration"/>
    /// contract can be retrieved when a runtime exposes startup configuration data.
    /// </remarks>
    public interface IConfig
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIGURATION ACCESS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>Attempts to retrieve a registered configuration contract.</summary>
        bool TryGet<TConfig>(out TConfig? configuration) where TConfig : class;
    }
}
