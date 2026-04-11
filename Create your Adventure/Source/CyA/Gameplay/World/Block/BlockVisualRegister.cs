namespace Create_your_Adventure.Source.CyA.GameLogic.World.Block
{
    /// <summary>
    /// Provides static registration of core vanilla block visuals.
    /// Contains minimal set of visuals required for engine to function.
    /// Call RegisterAll() during engine initialization to populate visual registry.
    /// Mods and texture packs can register additional visuals or replace these.
    /// </summary>
    public static class BlockVisualRegister
    {
        /// <summary>
        /// Registers all core vanilla block visuals with the specified registry.
        /// Includes debug visual (missing blocks) and basic terrain blocks.
        /// Air block has no visual - it's never rendered so no registration needed.
        /// </summary>
        /// <param name="registry">The visual registry to populate with vanilla visuals.</param>
        public static void RegisterAll(IBlockVisualRegistry registry)
        {
            // ════════════════════════════════════════════════════════════
            // Register
            // ════════════════════════════════════════════════════════════
            // ═══ Air — no visual registration needed
            // ═══ Air blocks (ID 0) are skipped during mesh generation

            // ═══ Missing — Debug checkerboard texture for undefined blocks
            // ═══ Prevents crashes when loading worlds with removed mods
            registry.Register(BlockVisual.Create(
                "cya:missing", "debug_block", BlockRenderType.Opaque));

            // ═══ Dirt — uniform texture on all faces
            registry.Register(BlockVisual.Create("dirt", "dirt"));

            // ═══ Stone — uniform texture on all faces
            registry.Register(BlockVisual.Create("stone", "stone"));
        }
    }
}