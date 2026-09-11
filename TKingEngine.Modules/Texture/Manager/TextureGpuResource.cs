using TKingEngine.Graphics.Resources;
using TKingEngine.Graphics.Binding;

namespace TKingEngine.Modules.Texture.Manager
{
    internal sealed class TextureGpuResource : IDisposable
    {
        public TextureGpuResource(GraphicsImage image, GraphicsImageView view, GraphicsSampler sampler)
        {
            Image = image;
            View = view;
            Sampler = sampler;
        }

        private GraphicsImage Image { get; }
        private GraphicsImageView View { get; }
        private GraphicsSampler Sampler { get; set; }

        public GraphicsTextureResource AsGraphicsResource()
            => new(Image, View, Sampler);

        public void ReplaceSampler(GraphicsSampler sampler)
        {
            ArgumentNullException.ThrowIfNull(sampler);
            Sampler.Dispose();
            Sampler = sampler;
        }

        public void Dispose()
        {
            Sampler.Dispose();
            View.Dispose();
            Image.Dispose();
        }
    }
}
