using StbImageSharp;

using TKingEngine.Internal.Image;

using TKingEngine.Infrastructure.Image.Backend.Context;

namespace TKingEngine.Infrastructure.Image.Integration.StbImage
{
    /// <summary>
    /// StbImageSharp-backed image decoder.
    /// </summary>
    internal sealed class StbImageBackend : IImageBackend
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ImageBackendContext _context;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public StbImageBackend(ImageBackendContext context)
        {
            this._context = context ?? throw new ArgumentNullException(nameof(context));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // IMAGE DECODING
        // ════════════════════════════════════════════════════════════════════════════════
        public DecodedImage Decode(ReadOnlyMemory<byte> encodedData)
        {
            if (encodedData.IsEmpty)
                throw new ArgumentException(
                    "Encoded image data cannot be empty.",
                    nameof(encodedData)
                    );

            ImageResult image = ImageResult.FromMemory(
                encodedData.ToArray(),
                ColorComponents.RedGreenBlueAlpha
                );

            _context.Logger.Debug(
                TKingEngine.API.Infrastructure.Logger.Category.LogCategory.Backend,
                nameof(StbImageBackend),
                $"Decoded image ({image.Width}x{image.Height})."
                );

            return new DecodedImage(
                checked((uint)image.Width),
                checked((uint)image.Height),
                ImagePixelFormat.Rgba8Unorm,
                image.Data
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE DISPOSAL
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
        }
    }
}
