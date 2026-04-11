using Create_your_Adventure.Source.CyA.GameLogic.World.Block;
using Silk.NET.Maths;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Raycast
{
    /// <summary>
    /// Voxel raycaster using the Amanatides & Woo DDA grid traversal algorithm.
    /// Traverses voxel space exactly — no floating-point drift across chunk boundaries.
    ///
    /// Floating Origin:
    ///   Ray origin must be in stable world space (double precision).
    ///   Convert via: CameraManager.Instance.WorldBinding.LocalToWorld(Transform.LocalPosition)
    ///   Direction is rotation-only → no origin correction needed for direction.
    ///
    /// Performance:
    ///   Zero heap allocations per cast.
    ///   No sqrt in the hot loop.
    ///   Early-exit on maxDistance before any block lookup.
    /// </summary>
    public sealed class VoxelRaycaster : IRaycaster
    {
        // ════════════════════════════════════════════════════════════
        // DEPENDENCIES
        // ════════════════════════════════════════════════════════════
        private readonly IWorldAccessor World;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public VoxelRaycaster(IWorldAccessor world)
        {
            World = world;
        }

        // ════════════════════════════════════════════════════════════
        // CAST — IRaycaster (default predicate: IsCollidable)
        // ════════════════════════════════════════════════════════════
        RaycastHit IRaycaster.Cast(
            Vector3D<double> originWorld,
            Vector3D<double> directionNormalized,
            float maxDistance)
            => Cast(originWorld, directionNormalized, maxDistance, predicate: null);

        // ════════════════════════════════════════════════════════════
        // CAST — Full API with optional predicate
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Casts a ray through voxel space using DDA traversal.
        /// Checks the start voxel first — handles camera-inside-block cases correctly.
        /// Tie-break priority is deterministic: X beats Y beats Z on equal tMax values.
        /// </summary>
        /// <param name="originWorld">
        /// Ray start in world space (double precision, from OriginShift.LocalToWorld).
        /// </param>
        /// <param name="directionNormalized">
        /// Normalized direction vector. Must have length == 1.0.
        /// </param>
        /// <param name="maxDistance">Max ray length in blocks.</param>
        /// <param name="predicate">
        /// Optional filter. Null = RaycastFilters.Targetable (any non-air block).
        /// </param>
        public RaycastHit Cast(
            Vector3D<double> originWorld,
            Vector3D<double> directionNormalized,
            float maxDistance,
            Func<IBlockDefinition?, bool>? predicate = null)
        {
            // ═══ Guard: zero-length direction is undefined
            if (directionNormalized == Vector3D<double>.Zero)
                return RaycastHit.Miss;

            var isHit = predicate ?? RaycastFilters.Targetable;

            double dx = directionNormalized.X;
            double dy = directionNormalized.Y;
            double dz = directionNormalized.Z;

            double px = originWorld.X;
            double py = originWorld.Y;
            double pz = originWorld.Z;

            // ════════════════════════════════════════════════════════════
            // INIT — Starting voxel (floor of origin)
            // ════════════════════════════════════════════════════════════
            long bx = (long)Math.Floor(px);
            long by = (long)Math.Floor(py);
            long bz = (long)Math.Floor(pz);

            // ════════════════════════════════════════════════════════════
            // START-VOXEL CHECK
            // ════════════════════════════════════════════════════════════
            // ═══ Required when camera is inside a block or exactly touching a surface.
            // ═══ Normal = (0,0,0) signals "hit from inside" — caller decides how to handle it.
            if (World.TryGetBlock(bx, by, bz, out ushort startId, out var startDef)
                && isHit(startDef))
            {
                return new RaycastHit(originWorld, bx, by, bz, 0, 0, 0, 0.0, startId, startDef);
            }

            // ═══ Step direction: -1, 0, or +1 per axis
            int stepX = Math.Sign(dx);
            int stepY = Math.Sign(dy);
            int stepZ = Math.Sign(dz);

            // ════════════════════════════════════════════════════════════
            // INIT — tMax: t at which ray FIRST crosses each axis boundary
            // ════════════════════════════════════════════════════════════
            // stepX > 0: next boundary at bx+1  →  t = (bx+1 - px) / dx
            // stepX < 0: next boundary at bx    →  t = (bx   - px) / dx   ← FIX: must divide by dx
            // stepX == 0: never crosses X       →  +∞
            //
            // CRITICAL: the negative-step branch MUST divide by the direction component.
            // Without it, tMax is the raw signed offset (can be negative), which breaks
            // the axis-selection order and sends the ray in the wrong direction entirely.

            double tMaxX = stepX > 0 ? (bx + 1.0 - px) / dx
                         : stepX < 0 ? (bx       - px) / dx
                         : double.PositiveInfinity;

            double tMaxY = stepY > 0 ? (by + 1.0 - py) / dy
                         : stepY < 0 ? (by       - py) / dy
                         : double.PositiveInfinity;

            double tMaxZ = stepZ > 0 ? (bz + 1.0 - pz) / dz
                         : stepZ < 0 ? (bz       - pz) / dz
                         : double.PositiveInfinity;

            // ════════════════════════════════════════════════════════════
            // INIT — tDelta: distance between consecutive crossings per axis
            // ════════════════════════════════════════════════════════════
            double tDeltaX = stepX != 0 ? Math.Abs(1.0 / dx) : double.PositiveInfinity;
            double tDeltaY = stepY != 0 ? Math.Abs(1.0 / dy) : double.PositiveInfinity;
            double tDeltaZ = stepZ != 0 ? Math.Abs(1.0 / dz) : double.PositiveInfinity;

            // ═══ Normal accumulator (set in the stepping branch, read on hit)
            int normalX = 0, normalY = 0, normalZ = 0;

            // ════════════════════════════════════════════════════════════
            // DDA LOOP — advance one voxel at a time
            // ════════════════════════════════════════════════════════════
            while (true)
            {
                // ═══ Pick the axis with the smallest tMax → first boundary to cross
                double t;

                // ═══ Deterministic tie-break: X > Y > Z priority on equal tMax values.
                // ═══ Uses <= so ties are resolved by the first condition, not by float luck.
                if (tMaxX <= tMaxY && tMaxX <= tMaxZ)
                {
                    // ═══ X axis crossed first
                    t = tMaxX;
                    if (t > maxDistance) break;

                    bx     += stepX;
                    tMaxX  += tDeltaX;
                    normalX = -stepX; normalY = 0; normalZ = 0;
                }

                else if (tMaxY <= tMaxZ)
                {
                    // ═══ Y axis crossed first
                    t = tMaxY;
                    if (t > maxDistance) break;

                    by     += stepY;
                    tMaxY  += tDeltaY;
                    normalX = 0; normalY = -stepY; normalZ = 0;
                }
                else
                {
                    // ═══ Z axis crossed first (also handles tMaxY == tMaxZ tie)
                    t = tMaxZ;
                    if (t > maxDistance) break;

                    bz     += stepZ;
                    tMaxZ  += tDeltaZ;
                    normalX = 0; normalY = 0; normalZ = -stepZ;
                }

                // ════════════════════════════════════════════════════════════
                // BLOCK CHECK — query world after stepping into new voxel
                // ════════════════════════════════════════════════════════════
                // ═══ Chunk not loaded → ray continues through unloaded space
                if (!World.TryGetBlock(bx, by, bz, out ushort blockId, out var definition))
                    continue;

                if (!isHit(definition)) continue;

                // ════════════════════════════════════════════════════════════
                // HIT — build result
                // ════════════════════════════════════════════════════════════
                // ═══ Precise hit point: exact surface entry point (on voxel face)
                var hitPoint = new Vector3D<double>(
                    px + dx * t,
                    py + dy * t,
                    pz + dz * t
                    );

                return new RaycastHit(
                    hitPoint,
                    bx, by, bz,
                    normalX, normalY, normalZ,
                    t,
                    blockId,
                    definition
                );
            }

            // ═══ Ray exhausted without hit
            return RaycastHit.Miss;
        }
    }
}