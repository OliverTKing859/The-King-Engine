using Create_your_Adventure.Source.Engine.Assets;

namespace Create_your_Adventure.Source.Engine.World.Block
{
    public sealed class BlockDefinition : IBlockDefinition
    {
        // ══════════════════════════════════════════════════
        // PROPERTIES
        // ══════════════════════════════════════════════════
        public ResourceLocation Id { get; private init; }

        public string LocalizationKey { get; private init; } // ═══ "block.cya.dirt"
        public BlockRenderType RenderType { get; private init; }
        public CollisionShape Collision { get; private init; }

        // ═══ Derived properties — no storage, just logic
        public bool IsSolid         => RenderType   == BlockRenderType.Opaque;
        public bool IsTransparent   => RenderType   is BlockRenderType.Transparent
                                                    or BlockRenderType.Liquid;
        public bool IsCollidable    => Collision    != CollisionShape.None;
        public bool IsAir           => RenderType   == BlockRenderType.Invisible;

        // ═══ TextureName will be retrieved later from the JSON Block Model
        // ═══ For now: Fallback using the ResourceLocation path
        public string TextureName => Id.Path; // ═══ "cya:dirt" → "dirt"

        // ══════════════════════════════════════════════════
        // FACTORY
        // ══════════════════════════════════════════════════
        public static BlockDefinition Create(
            string id,
            BlockRenderType renderType = BlockRenderType.Opaque,
            CollisionShape collision = CollisionShape.Full
            )
        {
            var loc = ResourceLocation.Parse(id);
            return new BlockDefinition
            {
                Id = loc,
                LocalizationKey = $"block.{loc.Namespace}.{loc.Path}",
                RenderType = renderType,
                Collision = collision
            };
        }

        public override string ToString()
        {
            return Id.FullName;
        }
    }
}
