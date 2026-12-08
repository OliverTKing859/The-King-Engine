using TKingEngine.Graphics.Image;
using TKingEngine.Graphics.Sampler;

namespace TKingEngine.Graphics.Binding.Resource
{
    internal sealed record class GraphicsTextureResource(
        GraphicsImage     Image,
        GraphicsImageView ImageView,
        GraphicsSampler   Sampler
    );
}
