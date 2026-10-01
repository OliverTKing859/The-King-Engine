using System;
using TKingEngine.Internal.Image;

namespace TKingEngine.Infrastructure.Image.Integration.StbImage
{
    internal interface IImageBackend : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // IMAGE DECODING
        // ════════════════════════════════════════════════════════════════════════════════
        DecodedImage Decode(ReadOnlyMemory<byte> encodedData);
    }
}
