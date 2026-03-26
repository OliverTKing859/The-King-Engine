namespace Create_your_Adventure.Source.Engine.World.Block
{
    public static class BlockVisualRegister
    {
        public static void RegisterAll(IBlockVisualRegistry registry)
        {
            // ═══ Air — no visuals required, never rendered

            // ═══ Missing — Debug Texture
            registry.Register(BlockVisual.Create(
                "cya:missing", "debug_block", BlockRenderType.Opaque));

            // ═══ Dirt — all faces the same
            registry.Register(BlockVisual.Create("dirt", "dirt"));

            // ═══ Stone — all faces the same
            registry.Register(BlockVisual.Create("stone", "stone"));
        }
    }
}