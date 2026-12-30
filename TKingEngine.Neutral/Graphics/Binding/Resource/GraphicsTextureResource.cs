using TKingEngine.Neutral.Graphics.Image;
using TKingEngine.Neutral.Graphics.Sampler;

namespace TKingEngine.Neutral.Graphics.Binding.Resource
{
    public sealed record class GraphicsTextureResource(
        GraphicsImage     Image,
        GraphicsImageView ImageView,
        GraphicsSampler   Sampler
        );
}
