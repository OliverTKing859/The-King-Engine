namespace Create_your_Adventure.Source.CyA.GameLogic.World.Chunk
{
    /// <summary>
    /// Represents a three-dimensional, fixed-size chunk of blocks within a voxel-based world.
    /// Chunks are the fundamental building blocks of infinite voxel worlds, partitioning the world into
    /// manageable 16x16x16 cubic sections for efficient storage, rendering, and processing.
    /// Each block is identified by a ushort ID (0-65535) for future mod compatibility.
    /// </summary>
    public class Chunk
    {
        // ════════════════════════════════════════════════════════════
        // Fields / Constants
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// The fixed size of a chunk in blocks along each axis (width, height, depth).
        /// Standard value: 16 blocks (16x16x16 = 4096 blocks per chunk).
        /// </summary>
        public const int Size = 16;

        /// <summary>
        /// Gets the chunk coordinate that identifies this chunk's position in the world grid.
        /// Chunks are positioned in a 3D grid where each coordinate represents a 16x16x16 section.
        /// </summary>
        public readonly ChunkCoord Coord;

        // ════════════════════════════════════════════════════════════
        // STATE FLAGS
        // ════════════════════════════════════════════════════════════
        public bool IsDirty { get; private set; } = true;

        public bool NeedsToMesh { get; private set; } = true;

        public bool NeedsNeighborUpdate { get; private set; } = false;

        // ════════════════════════════════════════════════════════════
        // STATE MANAGEMENT
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Marks the current object as dirty, indicating that its state has changed since the last clean state was
        /// recorded.
        /// </summary>
        public void MarkDirty() => IsDirty = true;
        public void MarkClean() => IsDirty = false;

        public void MarkNeedsToMesh() => NeedsToMesh = true;
        public void MarkMeshed() => NeedsToMesh = false;

        public void MarkNeedsNeighborUpdated() => NeedsNeighborUpdate = true;
        public void MarkNeighborUpdated() => NeedsNeighborUpdate = false;

        // ════════════════════════════════════════════════════════════
        // BLOCK DATA
        // ════════════════════════════════════════════════════════════
        // ═══ byte = 255 Blocktypen, 0 = Luft
        // ═══ Later, it is converted using a complex string-to-ID system
        // ═══ Example: Mod compatibility
        private readonly ushort[,,] blocks = new ushort[Size, Size, Size];


        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new chunk at the specified world grid position.
        /// All blocks are initialized to air (ID = 0) by default.
        /// </summary>
        /// <param name="coord">The chunk coordinate specifying this chunk's position in the world grid.</param>
        public Chunk(ChunkCoord coord) => Coord = coord;

        // ════════════════════════════════════════════════════════════
        // BLOCK ACCESS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the block ID at the specified local chunk coordinates.
        /// Coordinates must be within bounds [0, Size-1] for each axis.
        /// </summary>
        /// <param name="x">Local X coordinate within the chunk (0-15).</param>
        /// <param name="y">Local Y coordinate within the chunk (0-15).</param>
        /// <param name="z">Local Z coordinate within the chunk (0-15).</param>
        /// <returns>The block ID at the specified position (0 = air).</returns>
        public ushort GetBlock(int x, int y, int z) => blocks[x, y, z];

        /// <summary>
        /// Sets the block ID at the specified local chunk coordinates.
        /// Coordinates must be within bounds [0, Size-1] for each axis.
        /// Use ID 0 to set air blocks. Flags the chunk as dirty if the block changes.
        /// </summary>
        /// <param name="x">Local X coordinate within the chunk (0-15).</param>
        /// <param name="y">Local Y coordinate within the chunk (0-15).</param>
        /// <param name="z">Local Z coordinate within the chunk (0-15).</param>
        /// <param name="id">The block ID to assign (0 = air, 1-65535 = block types).</param>
        public void SetBlock(int x, int y, int z, ushort id)
        {
            if (blocks[x, y, z] == id) return;

            blocks[x, y, z] = id;
            MarkDirty();
            MarkNeedsToMesh();

            if (x == 0 || x == Size - 1 ||
                y == 0 || y == Size - 1 ||
                z == 0 || z == Size - 1)
            {
                MarkNeedsNeighborUpdated();
            }
        }

        // ════════════════════════════════════════════════════════════
        // QUERY METHODS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Checks if the block at the specified coordinates is air (empty space).
        /// Used by mesh builders to determine face visibility and culling.
        /// </summary>
        /// <param name="x">Local X coordinate within the chunk (0-15).</param>
        /// <param name="y">Local Y coordinate within the chunk (0-15).</param>
        /// <param name="z">Local Z coordinate within the chunk (0-15).</param>
        /// <returns>True if the block is air (ID = 0), false otherwise.</returns>
        public bool IsAir(int x, int y, int z) => blocks[x, y, z] == 0;

        /// <summary>
        /// Checks if the specified coordinates are within the valid chunk bounds.
        /// Used to prevent out-of-bounds access when querying neighboring blocks for mesh generation.
        /// </summary>
        /// <param name="x">Local X coordinate to validate.</param>
        /// <param name="y">Local Y coordinate to validate.</param>
        /// <param name="z">Local Z coordinate to validate.</param>
        /// <returns>True if all coordinates are in range [0, Size-1], false otherwise.</returns>
        public bool IsInBounds(int x, int y, int z) =>
            x >= 0 && x < Size &&
            y >= 0 && y < Size &&
            z >= 0 && z < Size;
    }
}