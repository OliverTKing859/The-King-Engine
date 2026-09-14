using TKingEngine.API.Module.Camera;
using TKingEngine.Mathematics.Albredo;
using TKingEngine.Mathematics.Albredo.Vector3;

namespace TKingEngine.Modules.Camera
{
    /// <summary>
    /// Fachobjekt containing the state and mathematical behavior of one camera.
    /// </summary>
    internal sealed class Camera
    {
        private Vec3F<float> position;
        private Quat<float> rotation = Quat<float>.Identity;
        private CameraProjection projection = CameraProjection.Default;
        private float yawRadians;
        private float pitchRadians;
        private float rollRadians;

        public Vec3F<float> Position
        {
            get => position;
            set => position = value;
        }

        public Quat<float> Rotation
        {
            get => rotation;
        }

        public CameraProjection Projection
        {
            get => projection;
            set => projection = value;
        }

        public void SetAspectRatio(float aspectRatio)
        {
            if (aspectRatio <= 0f)
                throw new ArgumentOutOfRangeException(nameof(aspectRatio));

            if (projection.ProjectionType == CameraProjectionType.Perspective)
            {
                projection = CameraProjection.Perspective(
                    projection.FieldOfViewRadians,
                    aspectRatio,
                    projection.NearPlane,
                    projection.FarPlane);
            }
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
            => projection.ProjectionType == CameraProjectionType.Perspective
                ? Mat4x4<float>.CreatePerspective(
                    projection.FieldOfViewRadians,
                    projection.AspectRatio,
                    projection.NearPlane,
                    projection.FarPlane)
                : Mat4x4<float>.CreateOrthographic(
                    projection.OrthographicLeft,
                    projection.OrthographicRight,
                    projection.OrthographicBottom,
                    projection.OrthographicTop,
                    projection.NearPlane,
                    projection.FarPlane);

        public Mat4x4<float> ViewProjectionMatrix
            => ViewMatrix * ProjectionMatrix;

        public void Move(Vec3F<float> displacement)
            => position += displacement;

        public void RotateYaw(float radians)
        {
            yawRadians += radians;
            UpdateRotation();
        }

        public void RotatePitch(float radians)
        {
            pitchRadians = Math.Clamp(
                pitchRadians + radians,
                -MathF.PI / 2f + 0.01f,
                MathF.PI / 2f - 0.01f);
            UpdateRotation();
        }

        public void RotateRoll(float radians)
        {
            rollRadians += radians;
            UpdateRotation();
        }

        public void MoveForward(float distance)
            => position += rotation.RotateVector(-Vec3F<float>.UnitZ) * distance;

        public void MoveRight(float distance)
            => position += rotation.RotateVector(Vec3F<float>.UnitX) * distance;

        public void MoveUp(float distance)
            => position += rotation.RotateVector(Vec3F<float>.UnitY) * distance;

        public void SetEulerRotation(
            float yawRadians,
            float pitchRadians,
            float rollRadians)
        {
            this.yawRadians = yawRadians;
            this.pitchRadians = pitchRadians;
            this.rollRadians = rollRadians;
            UpdateRotation();
        }

        private void UpdateRotation()
            => rotation = Quat<float>.FromEuler(
                yawRadians,
                pitchRadians,
                rollRadians);
    }
}
