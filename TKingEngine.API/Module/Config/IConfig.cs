namespace TKingEngine.API.Module.Config
{
    /// <summary>
    /// Public marker boundary for game/engine configuration contracts.
    /// </summary>
    /// <remarks>
    /// The contract intentionally contains no serialization, file-system, parser,
    /// writer, or runtime-state details. Concrete configuration contracts remain
    /// owned by the module or game that defines them.
    /// </remarks>
    public interface IConfig
    {
        /// <summary>Attempts to retrieve a registered configuration contract.</summary>
        bool TryGet<TConfig>(out TConfig? configuration)
            where TConfig : class;
    }
}
