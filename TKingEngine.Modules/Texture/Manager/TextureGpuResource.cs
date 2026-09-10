using TKingEngine.Graphics.Resources;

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
        private GraphicsSampler Sampler { get; }

        public void Dispose()
        {
            Sampler.Dispose();
            View.Dispose();
            Image.Dispose();
        }
    }
}
