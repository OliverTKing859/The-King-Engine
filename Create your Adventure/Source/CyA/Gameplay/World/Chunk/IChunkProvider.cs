namespace Create_your_Adventure.Source.CyA.GameLogic.World.Chunk
{
    /// <summary>
    /// Abstraction for chunk lookup by coordinate.
    /// Decouples WorldAccessor from ChunkManager singleton — enables testing and future server-worlds.
    /// ChunkManager implements this interface directly (it already has GetChunk).
    /// </summary>
    public interface IChunkProvider
    {
        // ════════════════════════════════════════════════════════════
        // LOOKUP
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Returns the chunk at the given coordinate, or null if not loaded.
        /// </summary>
        Chunk? GetChunk(ChunkCoord coord);
    }
}
