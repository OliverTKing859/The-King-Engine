using System;

using TKingEngine.Infrastructure.Image.Backend;
using TKingEngine.Internal.Image;

namespace TKingEngine.Infrastructure.Image.API.Wrapper
{
    /// <summary>
    /// Exposes the selected image backend through the internal engine contract.
    /// </summary>
    internal sealed class ImageServiceWrapper : IImageService
    {
        private readonly IImageBackend backend;
        private bool disposed;

        public ImageServiceWrapper(IImageBackend backend)
        {
            this.backend = backend ?? throw new ArgumentNullException(nameof(backend));
        }

        public DecodedImage Decode(ReadOnlyMemory<byte> encodedData)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            return backend.Decode(encodedData);
        }

        public void Dispose()
        {
            if (disposed)
                return;

            disposed = true;
            backend.Dispose();
        }
    }
}
