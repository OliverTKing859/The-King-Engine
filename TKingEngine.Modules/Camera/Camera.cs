using TKingEngine.API.Module.Camera;

using TKingEngine.Mathematics.Albredo;
using TKingEngine.Mathematics.Albredo.Vector3;

namespace TKingEngine.Modules.Camera
{
    /// <summary>
    /// Camera state and mathematical behavior for one camera.
    /// </summary>
    internal sealed class Camera
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private Vec3F<float>     position;
        private Quat<float>      rotation   = Quat<float>.Identity;
        private CameraProjection projection = CameraProjection.Default;

        private bool allowRoll;

        private const float MaxPitchRadians = 89f * MathF.PI / 180f;
        private const float RollReturnRate  = 5f;

        private float yawRadians;
        private float pitchRadians;
        private float rollRadians;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public Vec3F<float> Position
        {
            get => position;
            set => position = value;
        }

        public Quat<float> Rotation
        {
            get => rotation;
        }

        public bool AllowRoll
        {
            get => allowRoll;
            set
            {
                bool wasAllowed = allowRoll;

                allowRoll = value;

                if (!allowRoll && !wasAllowed)
                    rollRadians = 0f;

                UpdateRotation();
            }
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
                Vec3F<float> up      = rotation.RotateVector( Vec3F<float>.UnitY);

                return Mat4x4<float>.CreateLookAt(
                    position,
                    position + forward,
                    up
                );
            }
        }

        public Mat4x4<float> ProjectionMatrix
            => projection.ProjectionType == CameraProjectionType.Perspective
                ? Mat4x4<float>.CreatePerspective(
                    projection.FieldOfViewRadians,
                    projection.AspectRatio,
                    projection.NearPlane,
                    projection.FarPlane
                )
                : Mat4x4<float>.CreateOrthographic(
                    projection.OrthographicLeft,
                    projection.OrthographicRight,
                    projection.OrthographicBottom,
                    projection.OrthographicTop,
                    projection.NearPlane,
                    projection.FarPlane
                );

        public Mat4x4<float> ViewProjectionMatrix
            => ViewMatrix * ProjectionMatrix;

        // ════════════════════════════════════════════════════════════════════════════════
        // CAMERA TRANSFORM
        // ════════════════════════════════════════════════════════════════════════════════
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
                    projection.FarPlane
                );
            }
        }

        internal void Update(double deltaTime)
        {
            if (allowRoll || MathF.Abs(rollRadians) <= 0.0001f)
                return;

            float delta =  Math.Max(0f, (float)deltaTime);
            rollRadians *= MathF.Exp(-RollReturnRate * delta);

            if (MathF.Abs(rollRadians) <= 0.0001f)
                rollRadians = 0f;

            UpdateRotation();
        }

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
                -MaxPitchRadians,
                MaxPitchRadians
            );

            UpdateRotation();
        }

        public void RotateRoll(float radians)
        {
            if (!allowRoll)
                return;

            rollRadians += radians;

            UpdateRotation();
        }

        public void MoveForward(float distance)
            => position += rotation.RotateVector(-Vec3F<float>.UnitZ) * distance;

        public void MoveRight(float distance)
            => position += rotation.RotateVector( Vec3F<float>.UnitX) * distance;

        public void MoveUp(float distance)
            => position += rotation.RotateVector( Vec3F<float>.UnitY) * distance;

        public void SetEulerRotation(
            float yawRadians,
            float pitchRadians,
            float rollRadians
            )
        {
            this.yawRadians   = yawRadians;

            this.pitchRadians = Math.Clamp(
                pitchRadians,
                -MaxPitchRadians,
                MaxPitchRadians
             );

            this.rollRadians = allowRoll ? rollRadians : 0f;

            UpdateRotation();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private void UpdateRotation()
            => rotation = Quat<float>.FromEuler(
                yawRadians,
                pitchRadians,
                allowRoll ? rollRadians : 0f
            );
    }
}
