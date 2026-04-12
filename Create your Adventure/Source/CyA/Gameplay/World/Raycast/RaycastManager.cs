using Silk.NET.Maths;

namespace Create_your_Adventure.Source.CyA.Gameplay.World.Raycast
{
    /// <summary>
    /// Hybrid raycast manager: combines multiple IRaycaster instances (voxel, entity, physics)
    /// and returns the closest hit across all of them.
    ///
    /// Usage pattern:
    ///   1. Register raycasters once at startup (e.g. VoxelRaycaster).
    ///   2. Call CastAll() per frame for player interactions.
    ///   3. Later: Register EntityRaycaster without touching VoxelRaycaster.
    ///
    /// VoxelRaycaster and future raycasters remain fully independent.
    /// </summary>
    public sealed class RaycastManager
    {
        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public RaycastManager() { }

        // ════════════════════════════════════════════════════════════
        // REGISTRY
        // ════════════════════════════════════════════════════════════
        private readonly List<IRaycaster> Raycasters = [];

        /// <summary>Registers a raycaster to participate in CastAll queries.</summary>
        public void Register(IRaycaster raycaster)
        {
            if (!Raycasters.Contains(raycaster))
                Raycasters.Add(raycaster);
        }

        /// <summary>Removes a previously registered raycaster.</summary>
        public bool Unregister(IRaycaster raycaster)
            => Raycasters.Remove(raycaster);

        // ════════════════════════════════════════════════════════════
        // CAST — Hybrid (all raycasters, closest win)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Casts a ray through all registered raycasters and returns the closest hit.
        /// Raycasters are independent — voxel and entity hits are compared by distance.
        /// </summary>
        /// <param name="originWorld">World space origin (double precision).</param>
        /// <param name="directionNormalized">Normalized world direction.</param>
        /// <param name="maxDistance">Max ray distance in blocks.</param>
        /// <returns>Closest hit across all raycasters, or RaycastHit.Miss.</returns>
        public RaycastHit CastAll(
            Vector3D<double> originWorld,
            Vector3D<double> directionNormalized,
            float maxDistance
            )
        {
            RaycastHit closest = RaycastHit.Miss;

            foreach (var raycaster in Raycasters)
            {
                var hit = raycaster.Cast(originWorld, directionNormalized, maxDistance);

                if (hit.Hit && (!closest.Hit || hit.Distance < closest.Distance))
                    closest = hit;
            }

            return closest;
        }

        // ════════════════════════════════════════════════════════════
        // CAST — Typed (if only a specific raycaster is required)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Casts only through raycasters of the given type.
        /// Useful when you need voxel-only or entity-only queries.
        /// </summary>
        public RaycastHit CastOf<T>(
            Vector3D<double> originWorld,
            Vector3D<double> directionNormalized,
            float maxDistance)
            where T : IRaycaster
        {
            RaycastHit closest = RaycastHit.Miss;

            foreach (var raycaster in Raycasters)
            {
                if (raycaster is not T) continue;

                var hit = raycaster.Cast(originWorld, directionNormalized, maxDistance);

                if (hit.Hit && (!closest.Hit || hit.Distance < closest.Distance))
                    closest = hit;
            }

            return closest;
        }
    }
}