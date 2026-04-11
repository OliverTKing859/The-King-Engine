namespace Create_your_Adventure.Source.CyA.GameLogic.World.Chunk
{
    /// <summary>
    /// Contract for chunk terrain population strategies.
    /// Decouples terrain generation from the chunk loading pipeline.
    /// Implementations range from flat placeholder worlds to full noise-based generators.
    /// Called once per chunk when it is first created by ChunkGridSystem.
    /// </summary>
    public interface IChunkPopulator
    {
        // ════════════════════════════════════════════════════════════
        // POPULATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Fills the given chunk with block data.
        /// Implementations must use chunk.Coord for world-space placement decisions.
        /// Called before the chunk is registered with ChunkManager.
        /// </summary>
        /// <param name="chunk">The empty chunk to populate. Must not be null.</param>
        void Populate(Chunk chunk);
    }
}