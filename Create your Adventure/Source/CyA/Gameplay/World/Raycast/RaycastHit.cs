using Create_your_Adventure.Source.CyA.GameLogic.World.Block;
using Silk.NET.Maths;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Raycast
{
    /// <summary>
    /// Immutable result of a single raycast operation.
    /// Allocation-free: pure value type, no heap access.
    /// Contains all data needed for block interaction (dig, place, inspect).
    /// </summary>
    public readonly struct RaycastHit
    {
        // ════════════════════════════════════════════════════════════
        // HIT DATA
        // ════════════════════════════════════════════════════════════
        /// <summary>True if the ray hit any block.</summary>
        public readonly bool Hit;

        /// <summary>
        /// Exact surface point in world space (double precision).
        /// Lies exactly on the face of the hit block.
        /// </summary>
        public readonly Vector3D<double> HitPoint;

        /// <summary>Integer world-space position of the hit block.</summary>
        public readonly long BlockX;
        public readonly long BlockY;
        public readonly long BlockZ;

        /// <summary>
        /// Face normal of the hit surface.
        /// One component is ±1, the others are 0.
        /// Example: top face hit → (0, 1, 0).
        /// </summary>
        public readonly int NormalX;
        public readonly int NormalY;
        public readonly int NormalZ;

        /// <summary>
        /// Distance from ray origin to HitPoint in world units (blocks).
        /// Valid only when Hit == true.
        /// </summary>
        public readonly double Distance;

        /// <summary>Numeric block ID at the hit position (0 = air).</summary>
        public readonly ushort BlockId;

        /// <summary>Block definition at the hit position. Null if chunk is not loaded.</summary>
        public readonly IBlockDefinition? BlockDefinition;

        // ════════════════════════════════════════════════════════════
        // PLACEMENT HELPER
        // ════════════════════════════════════════════════════════════
        public (long X, long Y, long Z) PlacementPosition =>
            (BlockX + NormalX, BlockY + NormalY, BlockZ + NormalZ);

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR / FACTORY
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// World-space integer position where a new block would be placed.
        /// Equals BlockPos + HitNormal (the adjacent block on the hit face).
        /// Always verify this position is air/replaceable before placing.
        /// </summary>
        internal RaycastHit(
            Vector3D<double> hitPoint,
            long blockX, long blockY, long blockZ,
            int normalX, int normalY, int normalZ,
            double distance,
            ushort blockId,
            IBlockDefinition? blockDefinition
            )
        {
            Hit             = true;
            HitPoint        = hitPoint;
            BlockX          = blockX;
            BlockY          = blockY;
            BlockZ          = blockZ;
            NormalX         = normalX;
            NormalY         = normalY;
            NormalZ         = normalZ;
            Distance        = distance;
            BlockId         = blockId;
            BlockDefinition = blockDefinition;
        }

        // ════════════════════════════════════════════════════════════
        // MISS SENTINEL
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Represents a ray that hit nothing.
        /// Default struct value: Hit = false, all fields zero/null.
        /// </summary>
        public static RaycastHit Miss => default;
    }
}