using Create_your_Adventure.Source.CyA.GameLogic.World.Block;
using System.Runtime.CompilerServices;

using ChunkNs = Create_your_Adventure.Source.CyA.GameLogic.World.Chunk;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Raycast
{
    /// <summary>
    /// Concrete IWorldAccessor backed by IChunkProvider and IBlockRegistry.
    /// All coordinate math (floor division, local index) is centralised here —
    /// callers never need to handle chunk coordinate arithmetic manually.
    /// </summary>
    internal class WorldAccessor : IWorldAccessor
    {
        // ════════════════════════════════════════════════════════════
        // DEPENDENCIES
        // ════════════════════════════════════════════════════════════
        private readonly ChunkNs.IChunkProvider ChunkProvider;

        private readonly IBlockRegistry BlockRegistry;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates a WorldAccessor with injected chunk provider and block registry.
        /// Pass ChunkManager.Instance as provider in production code.
        /// </summary>
        public WorldAccessor(ChunkNs.IChunkProvider chunkProvider, IBlockRegistry registry)
        {
            ChunkProvider = chunkProvider;
            BlockRegistry = registry;
        }

        // ════════════════════════════════════════════════════════════
        // READ — IWorldAccessor
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public bool TryGetBlock(
            long worldX, long worldY, long worldZ,
            out ushort blockId,
            out IBlockDefinition? definition)
        {
            if (!TryResolve(worldX, worldY, worldZ, out var chunk, out int lx, out int ly, out int lz))
            {
                blockId    = 0;
                definition = null;
                return false;
            }

            blockId    = chunk!.GetBlock(lx, ly, lz);
            definition = BlockRegistry.Get(blockId);
            return true;
        }

        // ════════════════════════════════════════════════════════════
        // WRITE — IWorldAccessor
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public bool TrySetBlock(long worldX, long worldY, long worldZ, ushort blockId)
        {
            if (!TryResolve(worldX, worldY, worldZ, out var chunk, out int lx, out int ly, out int lz))
                return false;

            chunk!.SetBlock(lx, ly, lz, blockId);
            return true;
        }

        // ════════════════════════════════════════════════════════════
        // SHARED RESOLUTION HELPER
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Resolves world coordinates to a chunk and local block indices.
        /// Single point of truth for floor division and local index calculation.
        /// Handles negative coordinates correctly — no caller needs to worry about this.
        /// </summary>
        private bool TryResolve(
            long worldX, long worldY, long worldZ,
            out ChunkNs.Chunk? chunk,
            out int lx, out int ly, out int lz
            )
        {
            // ═══ Floor division: correct for negative world coords
            // ═══ Example: FloorDiv(-1, 16) = -1  (C# gives 0 — wrong)
            long cx = FloorDiv(worldX, ChunkNs.Chunk.Size);
            long cy = FloorDiv(worldY, ChunkNs.Chunk.Size);
            long cz = FloorDiv(worldZ, ChunkNs.Chunk.Size);

            chunk = ChunkProvider.GetChunk(new ChunkNs.ChunkCoord(cx, cy, cz));

            if (chunk is null)
            {
                lx = ly = lz = 0;
                return false;
            }

            // ═══ Local index is always [0, Chunk.Size) after correct floor division
            lx = (int)(worldX - cx * ChunkNs.Chunk.Size);
            ly = (int)(worldY - cy * ChunkNs.Chunk.Size);
            lz = (int)(worldZ - cz * ChunkNs.Chunk.Size);
            return true;
        }

        // ════════════════════════════════════════════════════════════
        // HELPERS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Floor division toward negative infinity — required for correct voxel chunk mapping.
        /// C# integer division truncates toward zero: -1 / 16 = 0 (wrong), floor = -1 (correct).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static long FloorDiv(long a, long b)
        {
            // ═══ C# truncates toward zero; subtract 1 if negative remainder
            long q = a / b;
            return (a % b < 0) ? q - 1 : q;
        }
    }
}