using System;

using TKingEngine.Infrastructure.Image.Backend.Context;

namespace TKingEngine.Infrastructure.Image.Backend.Resolver
{
    internal sealed class ImageBackendResolver : IImageBackendResolver
    {
        private readonly ImageBackendContext context;

        public ImageBackendResolver(ImageBackendContext context)
        {
            this.context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public IImageBackend Resolve()
            => new StbImageBackend(context);
    }
}
