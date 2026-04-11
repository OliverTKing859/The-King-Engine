using Silk.NET.Maths;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Raycast
{
    /// <summary>
    /// Extension point for the hybrid raycasting system.
    /// Implement this interface to add a new raycast type (voxel, entity, physics, etc.).
    /// All raycasters are managed and combined by RaycastManager.
    /// </summary>
    public interface IRaycaster
    {
        // ════════════════════════════════════════════════════════════
        // CAST
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Casts a ray and returns the closest hit.
        /// </summary>
        /// <param name="originWorld">
        /// Ray origin in world space (double precision).
        /// Obtain via: CameraManager.Instance.WorldBinding.LocalToWorld(Transform.LocalPosition)
        /// </param>
        /// <param name="directionNormalized">
        /// Normalized ray direction in world space.
        /// Obtain via: Transform.Forward cast to Vector3D&lt;double&gt;.
        /// Must be normalized — undefined behavior otherwise.
        /// </param>
        /// <param name="maxDistance">Maximum ray distance in blocks.</param>
        /// <returns>Hit result. Check Hit == true before reading other fields.</returns>
        RaycastHit Cast(
            Vector3D<double> originWorld,
            Vector3D<double> directionNormalized,
            float maxDistance
            );
    }
}
