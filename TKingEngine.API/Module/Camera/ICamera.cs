using TKingEngine.Mathematics.Albredo;
using TKingEngine.Mathematics.Albredo.Vector3;

namespace TKingEngine.API.Module.Camera
{
    /// <summary>
    /// Public, backend-neutral contract for an input-independent 3D camera.
    /// </summary>
    public interface ICamera
    {
        Vec3F<float> Position { get; set; }

        Quat<float> Rotation { get; set; }

        CameraProjection Projection { get; set; }

        Mat4x4<float> ViewMatrix { get; }

        Mat4x4<float> ProjectionMatrix { get; }

        Mat4x4<float> ViewProjectionMatrix { get; }

        /// <summary>
        /// Sets yaw, pitch, and roll in radians using the mathematics layer's Euler convention.
        /// </summary>
        void SetEulerRotation(float yawRadians, float pitchRadians, float rollRadians);
    }
}
