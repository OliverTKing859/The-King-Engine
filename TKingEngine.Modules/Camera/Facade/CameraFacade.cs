using TKingEngine.API.Module.Camera;

using TKingEngine.Mathematics.Albredo;
using TKingEngine.Mathematics.Albredo.Vector3;

using TKingEngine.Modules.Camera.Manager;

namespace TKingEngine.Modules.Camera.Facade
{
    /// <summary>
    /// Public-facing camera access layer that hides camera ownership and implementation details.
    /// </summary>
    internal sealed class CameraFacade : ICamera
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly CameraManager _manager;

        // ════════════════════════════════════════════════════════════════════════════════
        // CAMERA TRANSFORM
        // ════════════════════════════════════════════════════════════════════════════════
        public Vec3F<float> Position
        {
            get => ActiveCamera.Position;
            set => ActiveCamera.Position = value;
        }

        public Quat<float> Rotation
        {
            get => ActiveCamera.Rotation;
        }

        public bool AllowRoll
        {
            get => ActiveCamera.AllowRoll;
            set => ActiveCamera.AllowRoll = value;
        }

        public CameraProjection Projection
        {
            get => ActiveCamera.Projection;
            set => ActiveCamera.Projection = value;
        }

        public Mat4x4<float> ViewMatrix           => ActiveCamera.ViewMatrix;

        public Mat4x4<float> ProjectionMatrix     => ActiveCamera.ProjectionMatrix;

        public Mat4x4<float> ViewProjectionMatrix => ActiveCamera.ViewProjectionMatrix;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public CameraFacade(CameraManager manager)
        {
            this._manager = manager ?? throw new ArgumentNullException(nameof(manager));
        }

        public void SetAspectRatio(float aspectRatio)
            => ActiveCamera.SetAspectRatio(aspectRatio);

        public void Move(Vec3F<float> displacement)
            => ActiveCamera.Move(displacement);

        public void RotateYaw(float radians)
            => ActiveCamera.RotateYaw(radians);

        public void RotatePitch(float radians)
            => ActiveCamera.RotatePitch(radians);

        public void RotateRoll(float radians)
            => ActiveCamera.RotateRoll(radians);

        public void MoveForward(float distance)
            => ActiveCamera.MoveForward(distance);

        public void MoveRight(float distance)
            => ActiveCamera.MoveRight(distance);

        public void MoveUp(float distance)
            => ActiveCamera.MoveUp(distance);

        public void SetEulerRotation(
            float yawRadians,
            float pitchRadians,
            float rollRadians
            )
            => ActiveCamera.SetEulerRotation(
                yawRadians,
                pitchRadians,
                rollRadians
                );

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private Camera ActiveCamera
            => _manager.ActiveCamera
                ?? throw new InvalidOperationException(
                    "The camera manager has no active camera."
                    );
    }
}
