using Create_your_Adventure.Source.Engine.Core.Resources;

namespace Create_your_Adventure.Source.Engine.World.Block
{
    public sealed class BlockDefinition : IBlockDefinition
    {
        // ══════════════════════════════════════════════════
        // PROPERTIES
        // ══════════════════════════════════════════════════
        public ResourceId Id              { get; private init; }

        public string           LocalizationKey { get; private init; }
        public CollisionShape   Collision       { get; private init; }

        // ══════════════════════════════════════════════════
        // GAMEPLAY HELPERS — derived, no storage
        // ══════════════════════════════════════════════════
        public bool IsSolid         => Collision   == CollisionShape.Full;
        public bool IsCollidable    => Collision    != CollisionShape.None;
        public bool IsAir           { get; private init; }
        public bool IsReplaceable   { get; private init; }

        // ══════════════════════════════════════════════════
        // FACTORY
        // ══════════════════════════════════════════════════
        public static BlockDefinition Create(
            string id,
            CollisionShape collision = CollisionShape.Full,
            bool isAir = false,
            bool isReplaceable = false
            )
        {
            var loc = ResourceId.Parse(id);
            return new BlockDefinition
            {
                Id = loc,
                LocalizationKey = $"block.{loc.Namespace}.{loc.Path}",
                Collision = collision,
                IsAir = isAir,
                IsReplaceable = isReplaceable
            };
        }

        public override string ToString() => Id.FullName;
    }
}
