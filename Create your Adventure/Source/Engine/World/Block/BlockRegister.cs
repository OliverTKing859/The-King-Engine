using static Create_your_Adventure.Source.Engine.World.Block.BlockDefinition;

namespace Create_your_Adventure.Source.Engine.World.Block
{
    public static class BlockRegister
    {
        // ══════════════════════════════════════════════════
        // VANILLA BLOCKS
        // ══════════════════════════════════════════════════
        public static readonly IBlockDefinition Air = BlockDefinition.Create(
            "cya:air",
            BlockRenderType.Invisible,
            CollisionShape.None
        );

        public static readonly IBlockDefinition Dirt = BlockDefinition.Create(
            "cya:dirt"
        );

        public static readonly IBlockDefinition Stone = BlockDefinition.Create(
            "cya:stone"
        );

        // ══════════════════════════════════════════════════
        // REGISTRATION
        // ══════════════════════════════════════════════════
        public static void RegisterAll(IBlockRegistry registry)
        {
            registry.Register(Air);
            registry.Register(Dirt);
            registry.Register(Stone);
        }
    }
}