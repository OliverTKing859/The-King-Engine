using TKingEngine.API.Module.Assets;
using TKingEngine.API.Resources;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Texture.Format;

using TKingEngine.Modules.Assets.Registry;
using TKingEngine.Modules.Assets.Loader;
using TKingEngine.Modules.Resources;
using TKingEngine.Modules.Texture.Facade;
using TKingEngine.Modules.Texture.Manager;

namespace TKingEngine.Modules.Assets.Facade
{
    /// <summary>
    ///     High-level public access layer for loading assets by contract type.
    /// </summary>
    internal sealed class AssetsFacade : IAssets
    {
        private readonly IAssetTypeRegistry _registry;
        private readonly IAssetLoader _loader;
        private readonly ITextureManager _textures;
        private ITexture? _fallback;

        public AssetsFacade(IAssetTypeRegistry registry, IAssetLoader loader, ITextureManager textures)
        {
            ArgumentNullException.ThrowIfNull(registry);

            this._registry = registry;
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _textures = textures ?? throw new ArgumentNullException(nameof(textures));
        }

        public T Load<T>(string path) where T : class
            => _registry.Load<T>(path);

        public string LoadText(string path) => _loader.LoadTextAsset(path);

        public IContentRegistry CreateContentRegistry() => new ContentRegistry();

        public void SetFallbackTexture(ITexture? texture) => _fallback = texture;

        public ITexture GetFallbackTexture() => _fallback ?? new TextureFacade(_textures, _textures.CreateLogical(
            "tke:generated/debug_block", 2, 2, TextureFormat.Rgba8Unorm, 1,
            new byte[] { 255, 0, 255, 255, 0, 0, 0, 255, 0, 0, 0, 255, 255, 0, 255, 255 }));

        public TextureResolution ResolveTexture(string path)
        {
            try { return new TextureResolution(Load<ITexture>(path), path, false, null); }
            catch (FileNotFoundException e)
            {
                return new TextureResolution(GetFallbackTexture(), path, true, e.Message);
            }
        }
    }
}
