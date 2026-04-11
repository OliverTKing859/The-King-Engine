using Create_your_Adventure.Source.KingsEngine.Mesh;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Chunk
{
    /// <summary>
    /// Contract for all chunk mesh builder implementations.
    /// Implementations may differ in algorithm (Naive, Greedy, etc.)
    /// but must accept the same inputs: chunk data + neighbour context.
    /// </summary>
    public interface IChunkMeshBuilder
    {
        // ════════════════════════════════════════════════════════════
        // MESH BUILDER
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Builds a mesh for the given chunk.
        /// Neighbours are used for cross-boundary face visibility checks.
        /// </summary>
        IMesh Build(Chunk chunk, ChunkNeighborContext neighbours, string meshName);
    }
}