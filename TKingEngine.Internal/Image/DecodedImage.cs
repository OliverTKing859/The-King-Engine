namespace TKingEngine.Internal.Image
{
    /// <summary>
    /// Backend-neutral decoded image data.
    /// </summary>
    public readonly record struct DecodedImage
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public uint Width  { get; }
        public uint Height { get; }

        public ImagePixelFormat     Format    { get; }

        public ReadOnlyMemory<byte> PixelData { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public DecodedImage(
            uint                 width,
            uint                 height,
            ImagePixelFormat     format,
            ReadOnlyMemory<byte> pixelData
            )
        {
            if (width == 0)
                throw new ArgumentOutOfRangeException(nameof(width));

            if (height == 0)
                throw new ArgumentOutOfRangeException(nameof(height));

            if (pixelData.IsEmpty)
                throw new ArgumentException(
                    "Decoded image data cannot be empty.",
                    nameof(pixelData)
                    );

            Width     = width;
            Height    = height;
            Format    = format;
            PixelData = pixelData;
        }
    }
}
