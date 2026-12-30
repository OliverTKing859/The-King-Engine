using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Texture.Format;

using TKingEngine.Internal.Assets;
using TKingEngine.Internal.Image;

using TKingEngine.Modules.Texture.Facade;
using TKingEngine.Modules.Texture.Manager;

namespace TKingEngine.Modules.Texture.Loader
{
    /// <summary>
    /// Loads image files into backend-neutral logical textures.
    /// </summary>
    internal sealed class TextureLoader
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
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

            string normalizedAssetPath = AssetPathParser.NormalizeRelativePath(assetPath);

            if (_textureManager.Get(normalizedAssetPath) is { } cachedTexture)
                return new TextureFacade(_textureManager, cachedTexture);

            byte[] encodedImage = _assetLoader.LoadBinaryAsset(normalizedAssetPath);

            DecodedImage image = _imageServiceAccessor().Decode(encodedImage);

            var data = _textureManager.CreateLogical(
                normalizedAssetPath,
                image.Width,
                image.Height,
                ToTextureFormat(image.Format),
                GetMaximumMipLevels(image.Width, image.Height),
                image.PixelData
                );

            _logger.Info(
                LogCategory.Render,
                nameof(TextureLoader),
                $"Loaded texture asset '{normalizedAssetPath}' ({image.Width}x{image.Height})."
                );

            return new TextureFacade(_textureManager, data);
        }

        public TextureImageData LoadImage(string assetPath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assetPath);

            byte[] encodedImage = _assetLoader.LoadBinaryAsset(assetPath);
            DecodedImage image = _imageServiceAccessor().Decode(encodedImage);

            return new TextureImageData(
                ToTextureFormat(image.Format),
                [new TextureImageMipLevel(
                    image.Width,
                    image.Height,
                    image.PixelData
                    )]
                );
        }

        public ITexture Create(string name, TextureImageData image)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(image);

            int totalBytes = 0;
            foreach (TextureImageMipLevel level in image.MipLevels)
                totalBytes = checked(totalBytes + level.Rgba8.Length);

            byte[] payload = new byte[totalBytes];
            int offset = 0;
            foreach (TextureImageMipLevel level in image.MipLevels)
            {
                level.Rgba8.Span.CopyTo(payload.AsSpan(offset));
                offset += level.Rgba8.Length;
            }

            var data = _textureManager.CreateLogical(
                name,
                image.Width,
                image.Height,
                image.Format,
                checked((uint)image.MipLevels.Count),
                payload
                );

            return new TextureFacade(_textureManager, data);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private static TextureFormat ToTextureFormat(ImagePixelFormat format)
            => format switch
            {
                ImagePixelFormat.Rgba8Unorm => TextureFormat.Rgba8Unorm,
                _ => throw new ArgumentOutOfRangeException(
                    nameof(format),
                    format,
                    "Unsupported decoded image format."
                    )
            };

        private static uint GetMaximumMipLevels(uint width, uint height)
        {
            uint levels = 1;
            uint largest = Math.Max(width, height);

            while (largest > 1)
            {
                largest >>= 1;
                levels++;
            }

            return levels;
        }
    }
}
