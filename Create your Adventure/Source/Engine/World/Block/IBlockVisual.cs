using Create_your_Adventure.Source.Engine.Core.Resources;

namespace Create_your_Adventure.Source.Engine.World.Block
{
    public interface IBlockVisual
    {
        ResourceId BlockId { get; }

        BlockRenderType RenderType { get; }

        string GetTexture(BlockFace face);

        bool CullFace { get; }
    }
}
