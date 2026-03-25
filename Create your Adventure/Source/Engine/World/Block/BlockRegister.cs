namespace Create_your_Adventure.Source.Engine.World.Block
{
    public static class BlockRegister
    {
        // ══════════════════════════════════════════════════
        // VANILLA BLOCKS
        // ══════════════════════════════════════════════════
        public static readonly IBlockDefinition Air = BlockDefinition.Create(
            "cya:air",
            collision:      CollisionShape.None,
            isAir:          true,
            isReplaceable:  true
        );

        public static readonly IBlockDefinition Missing = BlockDefinition.Create(
            "cya:missing",
            collision:      CollisionShape.Full,
            isAir:          false,
            isReplaceable:  false
            );

        public static readonly IBlockDefinition Dirt = BlockDefinition.Create(
            "dirt"  // ═══ Default namespace "cya" → "cya:dirt"
        );

        public static readonly IBlockDefinition Stone = BlockDefinition.Create(
            "stone" // ═══ → "cya:stone"
        );

        // ══════════════════════════════════════════════════
        // REGISTRATION
        // ══════════════════════════════════════════════════
        public static void RegisterAll(IBlockRegistry registry)
        {
            registry.Register(Air);
            registry.Register(Missing);
            registry.Register(Dirt);
            registry.Register(Stone);
        }
    }
}