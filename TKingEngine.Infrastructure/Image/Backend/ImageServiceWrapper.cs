using TKingEngine.Internal.Image;

using TKingEngine.Infrastructure.Image.Integration.StbImage;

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
        private readonly IImageBackend _backend;
        private          bool          _disposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ImageServiceWrapper(IImageBackend backend)
        {
            this._backend = backend ?? throw new ArgumentNullException(nameof(backend));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // IMAGE SERVICE OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        public DecodedImage Decode(ReadOnlyMemory<byte> encodedData)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            return _backend.Decode(encodedData);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE DISPOSAL
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            _backend.Dispose();
        }
    }
}
