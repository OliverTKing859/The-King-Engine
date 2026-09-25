using TKingEngine.API.Module.Assets;

using TKingEngine.Modules.Assets.Registry;

namespace TKingEngine.Modules.Assets.Facade
{
    /// <summary>
    ///     High-level public access layer for loading assets by contract type.
    /// </summary>
    internal sealed class AssetsFacade : IAssets
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly IAssetTypeRegistry registry;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public AssetsFacade(IAssetTypeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);

            this.registry = registry;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ASSET LOADING
        // ════════════════════════════════════════════════════════════════════════════════
        public T Load<T>(string path) where T : class
            => registry.Load<T>(path);
    }
}
