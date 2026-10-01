using System;
using TKingEngine.Infrastructure.Image.Integration.StbImage;
using TKingEngine.Internal.Image;

namespace TKingEngine.Infrastructure.Image.Backend
{
    /// <summary>
    /// Exposes the selected image backend through the internal engine contract.
    /// </summary>
    internal sealed class ImageServiceWrapper : IImageService
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly IImageBackend backend;
        private bool disposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ImageServiceWrapper(IImageBackend backend)
        {
            this.backend = backend ?? throw new ArgumentNullException(nameof(backend));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // IMAGE SERVICE OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        public DecodedImage Decode(ReadOnlyMemory<byte> encodedData)
        {
            ObjectDisposedException.ThrowIf(disposed, this);

            return backend.Decode(encodedData);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE DISPOSAL
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (disposed)
                return;

            disposed = true;

            backend.Dispose();
        }
    }
}
