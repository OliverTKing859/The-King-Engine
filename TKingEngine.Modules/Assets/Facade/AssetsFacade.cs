using TKingEngine.API.Module.Assets;

using TKingEngine.Modules.Assets.Registry;

namespace TKingEngine.Modules.Assets.Facade
{
    /// <summary>
    ///     High-level public access layer for loading assets by contract type.
    /// </summary>
    internal sealed class AssetsFacade : IAssets
    {
        private readonly IAssetTypeRegistry registry;

        public AssetsFacade(IAssetTypeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);

            this.registry = registry;
        }

        public T Load<T>(string path) where T : class
            => registry.Load<T>(path);
    }
}
