using TKingEngine.API.Module.Camera;
using TKingEngine.Mathematics.Albredo;
using TKingEngine.Mathematics.Albredo.Vector3;

namespace TKingEngine.Modules.Camera
{
    /// <summary>
    /// Fachobjekt containing the state and mathematical behavior of one 3D camera.
    /// </summary>
    internal sealed class Camera
    {
        private Vec3F<float> position;
        private Quat<float> rotation = Quat<float>.Identity;
        private CameraProjection projection = CameraProjection.Default;

        public Vec3F<float> Position
        {
            get => position;
            set => position = value;
        }

        public Quat<float> Rotation
        {
            get => rotation;
            set => rotation = value.Normalize();
        }

        public CameraProjection Projection
        {
            get => projection;
            set => projection = value;
        }

        public Mat4x4<float> ViewMatrix
        {
            get
            {
                Vec3F<float> forward = rotation.RotateVector(-Vec3F<float>.UnitZ);
                Vec3F<float> up = rotation.RotateVector(Vec3F<float>.UnitY);

                return Mat4x4<float>.CreateLookAt(
                    position,
                    position + forward,
                    up);
            }
        }

        public Mat4x4<float> ProjectionMatrix
            => Mat4x4<float>.CreatePerspective(
                projection.FieldOfViewRadians,
                projection.AspectRatio,
                projection.NearPlane,
                projection.FarPlane);

        public Mat4x4<float> ViewProjectionMatrix
            => ViewMatrix * ProjectionMatrix;

        public void SetEulerRotation(
            float yawRadians,
            float pitchRadians,
            float rollRadians)
            => Rotation = Quat<float>.FromEuler(
                yawRadians,
                pitchRadians,
                rollRadians);
    }
}
