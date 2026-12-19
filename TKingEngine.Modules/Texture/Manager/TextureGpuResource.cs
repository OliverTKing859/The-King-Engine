using TKingEngine.Neutral.Graphics.Binding.Resource;
using TKingEngine.Neutral.Graphics.Image;
using TKingEngine.Neutral.Graphics.Sampler;

namespace TKingEngine.Modules.Texture.Manager
{
    /// <summary>Texture-owned GPU image and view; sampler lifetime is managed by TextureManager.</summary>
    internal sealed class TextureGpuResource : IDisposable
    {
        public TextureGpuResource(GraphicsImage image, GraphicsImageView view)
        {
            Image = image;
            View = view;
        }

        private GraphicsImage Image { get; }
        private GraphicsImageView View { get; }

        public GraphicsTextureResource AsGraphicsResource(GraphicsSampler sampler)
            => new(Image, View, sampler ?? throw new ArgumentNullException(nameof(sampler)));

        public void Dispose()
        {
            View.Dispose();
            Image.Dispose();
        }
    }
}
