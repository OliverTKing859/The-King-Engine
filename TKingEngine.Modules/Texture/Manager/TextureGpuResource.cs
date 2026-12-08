using TKingEngine.Graphics.Binding.Resource;
using TKingEngine.Graphics.Image;
using TKingEngine.Graphics.Sampler;

namespace TKingEngine.Modules.Texture.Manager
{
    internal sealed class TextureGpuResource : IDisposable
    {
        public TextureGpuResource(
            GraphicsImage image,
            GraphicsImageView view,
            GraphicsSampler sampler,
            TKingEngine.API.Module.Texture.TextureFilter filter)
        {
            Image = image;
            View = view;
            Sampler = sampler;
            Filter = filter;
        }

        private GraphicsImage Image { get; }
        private GraphicsImageView View { get; }
        private GraphicsSampler Sampler { get; set; }
        public TKingEngine.API.Module.Texture.TextureFilter Filter { get; private set; }

        public GraphicsTextureResource AsGraphicsResource()
            => new(Image, View, Sampler);

        /// <summary>
        ///     Replaces the active sampler and returns the old one without disposing it.
        ///     The caller is responsible for disposing the returned sampler at a safe point.
        /// </summary>
        public GraphicsSampler ReplaceSampler(
            GraphicsSampler sampler,
            TKingEngine.API.Module.Texture.TextureFilter filter)
        {
            ArgumentNullException.ThrowIfNull(sampler);
            GraphicsSampler old = Sampler;
            Sampler = sampler;
            Filter  = filter;
            return old;
        }

        public void Dispose()
        {
            Sampler.Dispose();
            View.Dispose();
            Image.Dispose();
        }
    }
}
