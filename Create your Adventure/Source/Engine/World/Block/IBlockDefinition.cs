using Create_your_Adventure.Source.Engine.Core.Resources;

namespace Create_your_Adventure.Source.Engine.World.Block
{
    public interface IBlockDefinition
    {
        ResourceId Id         { get; }

        string LocalizationKey      { get; }

        CollisionShape Collision    { get; }

        // ══════════════════════════════════════════════════
        // GAMEPLAY HELPERS
        // ══════════════════════════════════════════════════
        bool IsSolid        { get; }

        bool IsCollidable   { get; }
        bool IsAir          { get; }

        bool IsReplaceable  { get; }
    }
}