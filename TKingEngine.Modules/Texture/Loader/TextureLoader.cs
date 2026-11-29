using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Texture.Format;

using TKingEngine.Internal.Image;

using TKingEngine.Modules.Assets.Loader;
using TKingEngine.Modules.Texture.Facade;
using TKingEngine.Modules.Texture.Manager;

namespace TKingEngine.Modules.Texture.Loader
{
    /// <summary>
    /// Loads image files into backend-neutral logical textures.
    /// </summary>
    internal sealed class TextureLoader
    {
        private readonly ILogger _logger;

        private readonly IAssetLoader        _assetLoader;
        private readonly ITextureManager     _textureManager;

        private readonly Func<IImageService> _imageServiceAccessor;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public TextureLoader(
            ILogger             logger,
            IAssetLoader        assetLoader,
            ITextureManager     textureManager,
            Func<IImageService> imageServiceAccessor
            )
        {
            this._logger               = logger               ?? throw new ArgumentNullException(nameof(logger));
            this._assetLoader          = assetLoader          ?? throw new ArgumentNullException(nameof(assetLoader));
            this._textureManager       = textureManager       ?? throw new ArgumentNullException(nameof(textureManager));
            this._imageServiceAccessor = imageServiceAccessor ?? throw new ArgumentNullException(nameof(imageServiceAccessor));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TEXTURE LOADING
        // ════════════════════════════════════════════════════════════════════════════════
        public ITexture Load(string assetPath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assetPath);

            string normalizedAssetPath = NormalizeAssetPath(assetPath);

            if (_textureManager.Get(normalizedAssetPath) is { } cachedTexture)
                return new TextureFacade(_textureManager, cachedTexture);

            byte[] encodedImage = _assetLoader.LoadBinaryAsset(normalizedAssetPath);

            DecodedImage image = _imageServiceAccessor().Decode(encodedImage);

            var data = _textureManager.CreateLogical(
                normalizedAssetPath,
                image.Width,
                image.Height,
                ToTextureFormat(image.Format),
                1,
                image.PixelData
            );

            _logger.Info(
                LogCategory.Render,
                nameof(TextureLoader),
                $"Loaded texture asset '{normalizedAssetPath}' ({image.Width}x{image.Height})."
            );

            return new TextureFacade(_textureManager, data);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private static string NormalizeAssetPath(string assetPath)
            => assetPath
                .Replace(Path.DirectorySeparatorChar, '/')
                .Replace(Path.AltDirectorySeparatorChar, '/')
                .TrimStart('/');

        private static TextureFormat ToTextureFormat(ImagePixelFormat format)
            => format switch
            {
                ImagePixelFormat.Rgba8Unorm => TextureFormat.Rgba8Unorm,
                _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported decoded image format.")
        };
    }
}
