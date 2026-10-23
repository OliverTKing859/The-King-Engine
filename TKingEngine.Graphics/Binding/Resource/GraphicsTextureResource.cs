using TKingEngine.Graphics.Resources;

namespace TKingEngine.Graphics.Binding.Resource
{
    internal sealed record class GraphicsTextureResource(
        GraphicsImage     Image,
        GraphicsImageView ImageView,
        GraphicsSampler   Sampler
    );
}
