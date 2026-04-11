using Create_your_Adventure.Source.CyA.GameLogic.World.Block;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Raycast
{
    public interface IWorldAccessor
    {
        // ════════════════════════════════════════════════════════════
        // READ
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Reads the block at the given absolute world position.
        /// Returns false if the owning chunk is not loaded.
        /// </summary>
        bool TryGetBlock(
            long WorldX, long worldY, long worldZ,
            out ushort blockId,
            out IBlockDefinition? definition
            );

        // ════════════════════════════════════════════════════════════
        // WRITE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Sets the block at the given absolute world position.
        /// Returns false if the chunk is not loaded (no-op in that case).
        /// Uses correct floor division for negative coordinates — safe to call with any value.
        /// </summary>
        bool TrySetBlock(long worldX, long worldY, long worldZ, ushort blockId);
    }
}