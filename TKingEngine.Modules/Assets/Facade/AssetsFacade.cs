using TKingEngine.API.Module.Assets;
using TKingEngine.API.Resources;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Texture.Format;

using TKingEngine.Composition.Modules.Contracts.Assets;
using TKingEngine.Composition.Modules.Contracts;
using TKingEngine.Modules.Assets.Registry;
using TKingEngine.Modules.Resources;

namespace TKingEngine.Modules.Assets.Facade
{
    /// <summary>
    ///     High-level public access layer for loading assets by contract type.
    /// </summary>
    internal sealed class AssetsFacade : IAssets
    {
        private readonly IAssetTypeRegistry _registry;
        private readonly IAssetLoader _loader;
        private readonly ITextureAssetServices _textures;
        private ITexture? _fallback;

        public AssetsFacade(IAssetTypeRegistry registry, IAssetLoader loader, ITextureAssetServices textures)
        {
            ArgumentNullException.ThrowIfNull(registry);

            this._registry = registry;
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _textures = textures ?? throw new ArgumentNullException(nameof(textures));
        }

        public T Load<T>(string path) where T : class
            => _registry.Load<T>(path);

        public string LoadText(string path) => _loader.LoadTextAsset(path);

        public IReadOnlyList<MountedAssetFile> EnumerateFiles(string mountedDirectory, string searchPattern = "*")
            => _loader.EnumerateFiles(mountedDirectory, searchPattern).Select(static path => new MountedAssetFile(path)).ToArray();

        public TextureImageData LoadTextureImage(string path)
            => _textures.LoadImage(path, _loader);

        public ITexture CreateTexture(string name, TextureImageData image)
            => _textures.CreateTexture(name, image);

        public TextureSamplerCapabilities GetTextureSamplerCapabilities()
            => _textures.GetSamplerCapabilities();

        public ITextureSamplerPreparation PrepareTextureSamplers(IReadOnlyCollection<TextureSamplerSettings> profiles)
            => new TextureSamplerPreparationFacade(_textures.PrepareSamplers(profiles));

        public IContentRegistry CreateContentRegistry() => new ContentRegistryFacade(new ContentRegistry());

        public void SetFallbackTexture(ITexture? texture) => _fallback = texture;

        public ITexture GetFallbackTexture() => _fallback ??= _textures.CreateFallbackTexture();

        public TextureResolution ResolveTexture(string path)
        {
            try { return new TextureResolution(Load<ITexture>(path), path, false, null); }
            catch (FileNotFoundException e)
            {
                return new TextureResolution(GetFallbackTexture(), path, true, e.Message);
            }
        }

        private sealed class TextureSamplerPreparationFacade : ITextureSamplerPreparation
        {
            private readonly ITextureSamplerPreparationState _state;

            public TextureSamplerPreparationFacade(ITextureSamplerPreparationState state)
                => _state = state ?? throw new ArgumentNullException(nameof(state));

            public bool IsCompleted => _state.IsCompleted;
            public bool Succeeded => _state.Succeeded;
            public string? Error => _state.Error;
        }
    }
}
