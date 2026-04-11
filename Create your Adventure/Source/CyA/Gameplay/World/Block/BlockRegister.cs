namespace Create_your_Adventure.Source.CyA.GameLogic.World.Block
{
    /// <summary>
    /// Provides static definitions for core vanilla blocks and registration methods.
    /// Contains the minimal set of blocks required for the engine to function.
    /// All blocks are pre-created as static readonly fields for efficient access.
    /// Call RegisterAll() during engine initialization to add these to the block registry.
    /// </summary>
    public static class BlockRegister
    {
        // ════════════════════════════════════════════════════════════
        // VANILLA BLOCKS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Air block - represents empty space in the world.
        /// Always assigned numeric ID 0 in the registry.
        /// No collision, considered air, and replaceable by all other blocks.
        /// Skipped during mesh generation to avoid rendering empty space.
        /// </summary>
        public static readonly IBlockDefinition Air = BlockDefinition.Create(
            "cya:air",
            collision: CollisionShape.None,
            isAir: true,
            isReplaceable: true
        );

        /// <summary>
        /// Missing block - placeholder for undefined or unregistered blocks.
        /// Prevents crashes when loading worlds with removed mods.
        /// Renders as a distinct visual (typically magenta checkerboard).
        /// Solid collision to prevent falling through removed blocks.
        /// Not replaceable to avoid accidental overwriting.
        /// </summary>
        public static readonly IBlockDefinition Missing = BlockDefinition.Create(
            "cya:missing",
            collision: CollisionShape.Full,
            isAir: false,
            isReplaceable: false
            );

        /// <summary>
        /// Dirt block - basic terrain and building material.
        /// Full collision, not replaceable (must be broken to remove).
        /// Uses default namespace "cya" → full ID becomes "cya:dirt".
        /// </summary>
        public static readonly IBlockDefinition Dirt = BlockDefinition.Create(
            "cya:dirt"  // ═══ Default namespace "cya" → "cya:dirt"
        );

        /// <summary>
        /// Stone block - common underground material.
        /// Full collision, not replaceable (must be broken to remove).
        /// Uses default namespace "cya" → full ID becomes "cya:stone".
        /// </summary>
        public static readonly IBlockDefinition Stone = BlockDefinition.Create(
            "cya:stone" // ═══ → "cya:stone"
        );

        // ════════════════════════════════════════════════════════════
        // REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Registers all core vanilla blocks with the specified registry.
        /// Call this during engine initialization before any world loading.
        /// Air is always registered first to ensure it gets ID 0.
        /// </summary>
        /// <param name="registry">The block registry to populate with vanilla blocks.</param>
        public static void RegisterAll(IBlockRegistry registry)
        {
            registry.Register(Air);
            registry.Register(Missing);
            registry.Register(Dirt);
            registry.Register(Stone);
        }
    }
}