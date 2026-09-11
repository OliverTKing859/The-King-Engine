using System;

using TKingEngine.Internal.Image;

namespace TKingEngine.Infrastructure.Image.Backend
{
    internal interface IImageBackend : IDisposable
    {
        DecodedImage Decode(ReadOnlyMemory<byte> encodedData);
    }
}
