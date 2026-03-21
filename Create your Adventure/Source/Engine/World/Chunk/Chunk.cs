using Create_your_Adventure.Source.Engine.World.Chunk;

namespace Create_your_Adventure.Source.Engine.World.Chunk
{
    public class Chunk
    {
        // ══════════════════════════════════════════════════
        // Fields / Constants
        // ══════════════════════════════════════════════════
        public const int Size = 16;
        public readonly ChunkCoord Coord;

        // ═══ byte = 255 Blocktypen, 0 = Luft
        // ═══ Later, it is converted using a complex string-to-ID system
        // ═══ Example: Mod compatibility
        private readonly byte[,,] blocks = new byte[Size, Size, Size];

        // ══════════════════════════════════════════════════
        // Chunk
        // ══════════════════════════════════════════════════
        public Chunk(ChunkCoord coord) => Coord = coord;

        public byte GetBlock(int x, int y, int z) => blocks[x, y, z];
        public void SetBlock(int x, int y, int z, byte id) => blocks[x, y, z] = id;

        // ═══ Bounds check for adjacent queries from MeshBuilder
        public bool IsAir(int x, int y, int z) => blocks[x, y, z] == 0;

        public bool IsInBounds(int x, int y, int z) =>
            x >= 0 && x < Size &&
            y >= 0 && y < Size &&
            z >= 0 && z < Size;
    }
}
