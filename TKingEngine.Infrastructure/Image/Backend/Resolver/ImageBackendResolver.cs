using System;

using TKingEngine.Infrastructure.Image.Backend.Context;
using TKingEngine.Infrastructure.Image.Integration.StbImage;

namespace TKingEngine.Infrastructure.Image.Backend.Resolver
{
    internal sealed class ImageBackendResolver : IImageBackendResolver
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ImageBackendContext _context;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ImageBackendResolver(ImageBackendContext context)
        {
            this._context = context ?? throw new ArgumentNullException(nameof(context));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND RESOLUTION
        // ════════════════════════════════════════════════════════════════════════════════
        public IImageBackend Resolve()
            => new StbImageBackend(_context);
    }
}
