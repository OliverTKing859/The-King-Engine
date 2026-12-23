using TKingEngine.API.Module.Assets;
using TKingEngine.API.Module.Texture;

using TKingEngine.Internal.Assets;

using TKingEngine.Modules.Texture.Contracts;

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
        private readonly IAssetTypeRegistry    _registry;
        private readonly IAssetLoader          _loader;
        private readonly ITextureAssetContract _textures;
        private          ITexture?             _fallback;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public AssetsFacade(
            IAssetTypeRegistry    registry,
            IAssetLoader          loader,
            ITextureAssetContract textures
            )
        {
            ArgumentNullException.ThrowIfNull(registry);

            this._registry = registry;
            _loader        = loader   ?? throw new ArgumentNullException(nameof(loader));
            _textures      = textures ?? throw new ArgumentNullException(nameof(textures));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ASSET ACCESS
        // ════════════════════════════════════════════════════════════════════════════════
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

        public void SetFallbackTexture(ITexture? texture) => _fallback = texture;

        public ITexture GetFallbackTexture() => _fallback ??= _textures.CreateFallbackTexture();

        public TextureResolution ResolveTexture(string path)
        {
            try
            {
                return new TextureResolution(
                    Load<ITexture>(path),
                    path,
                    false,
                    null
                );
            }

            catch (FileNotFoundException e)
            {
                return new TextureResolution(
                    GetFallbackTexture(),
                    path,
                    true,
                    e.Message
                );
            }
        }

        private sealed class TextureSamplerPreparationFacade : ITextureSamplerPreparation
        {
            private readonly ITextureSamplerPreparationState _state;

            public bool IsCompleted => _state.IsCompleted;
            public bool Succeeded => _state.Succeeded;
            public string? Error => _state.Error;

            public TextureSamplerPreparationFacade(ITextureSamplerPreparationState state)
                => _state = state ?? throw new ArgumentNullException(nameof(state));
        }
    }
}
