namespace TKingEngine.Internal.Image
{
    /// <summary>
    /// Internal bridge to the configured image decoding infrastructure.
    /// </summary>
    public interface IImageService : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // IMAGE DECODING
        // ════════════════════════════════════════════════════════════════════════════════
        DecodedImage Decode(ReadOnlyMemory<byte> encodedData);
    }
}
