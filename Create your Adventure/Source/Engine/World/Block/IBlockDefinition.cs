using Create_your_Adventure.Source.Engine.Assets;
using static Create_your_Adventure.Source.Engine.World.Block.BlockDefinition;

namespace Create_your_Adventure.Source.Engine.World.Block
{
    public interface IBlockDefinition
    {
        ResourceLocation Id         { get; }

        string LocalizationKey      { get; }
        
        BlockRenderType RenderType  { get; }

        CollisionShape Collision    { get; }

        bool IsSolid        { get; }

        bool IsTransparent  { get; }

        bool IsCollidable   { get; }
        bool IsAir          { get; }
        string TextureName  { get; } // ═══ Fallback until JSON models are available

    }
}
