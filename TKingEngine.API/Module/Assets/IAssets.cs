namespace TKingEngine.API.Module.Assets
{
    /// <summary>
    ///     Public asset facade for the game.
    /// </summary>
    public interface IAssets
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // ASSET ACCESS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Loads an asset relative to the asset directory.
        /// </summary>
        T Load<T>(string path) where T : class;
    }
}
