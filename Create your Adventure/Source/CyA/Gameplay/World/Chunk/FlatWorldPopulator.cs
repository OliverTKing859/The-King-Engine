using Create_your_Adventure.Source.KingsEngine.Core.Resources;
using Create_your_Adventure.Source.CyA.GameLogic.World.Block;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Chunk
{
    /// <summary>
    /// Flat-world terrain populator for testing and early development.
    /// Fills the bottom block layer (local y = 0) of Y=0 chunk slices with stone.
    /// All other chunk layers and vertical slices remain empty (air).
    ///
    /// Replace or extend this with a noise-based terrain generator later.
    /// Block IDs are resolved once at construction time to avoid per-call palette lookups.
    /// </summary>
    public sealed class FlatWorldPopulator : IChunkPopulator
    {
        // ════════════════════════════════════════════════════════════
        // CACHED BLOCK IDs
        // ════════════════════════════════════════════════════════════
        // ═══ Resolved once from the palette — avoids lookup overhead per block
        /// <summary>
        /// Resolves and caches all required block numeric IDs from the given palette.
        /// The palette must have "cya:stone" registered before calling this constructor.
        /// </summary>
        /// <param name="palette">Block palette used to resolve ResourceIds to numeric IDs.</param>
        private readonly ushort dirtId;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Fills the bottom block layer (local y = 0) of any Y=0 chunk with stone.
        /// Chunks at other vertical layers (Y != 0) are left empty.
        /// </summary>
        /// <param name="chunk">The chunk to populate.</param>
        public FlatWorldPopulator(IBlockRegistry registry)
        {
            dirtId = registry.GetNumericId(ResourceId.Parse("cya:dirt"));
        }

        // ════════════════════════════════════════════════════════════
        // POPULATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Fills the bottom block layer (local y = 0) of any Y=0 chunk with stone.
        /// Chunks at other vertical layers (Y != 0) are left empty.
        /// </summary>
        /// <param name="chunk">The chunk to populate.</param>
        public void Populate(Chunk chunk)
        {
            // ═══ Only the Y=0 layer has ground in a flat world
            if (chunk.Coord.Y != 0) return;

            // ═══ Fill entire bottom row (local y = 0) with stone
            for (int x = 0; x < Chunk.Size; x++)
                for (int z = 0; z < Chunk.Size; z++)
                    chunk.SetBlock(x, 0, z, dirtId);
        }
    }
}