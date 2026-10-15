using TKingEngine.Graphics.Resources;
using TKingEngine.Graphics.Binding.Resource;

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

        public void ReplaceSampler(
            GraphicsSampler sampler,
            TKingEngine.API.Module.Texture.TextureFilter filter)
        {
            ArgumentNullException.ThrowIfNull(sampler);
            Sampler.Dispose();
            Sampler = sampler;
            Filter = filter;
        }

        public void Dispose()
        {
            Sampler.Dispose();
            View.Dispose();
            Image.Dispose();
        }
    }
}
