using Silk.NET.Maths;

namespace Create_your_Adventure.Source.KingsEngine.Core
{
    /// <summary>
    /// Provides the camera/render origin for positioning objects in local render space.
    /// Game-layer systems use this to compute model matrices without depending on
    /// concrete camera or world-binding implementations.
    /// </summary>
    public interface IOriginProvider
    {
        /// <summary>
        /// Converts a world-space grid coordinate to a local render-space position.
        /// The implementation defines what "grid coordinate" means (e.g. chunk coord).
        /// </summary>
        Vector3D<float> GetLocalPosition(long x, long y, long z);
    }
}
