using TKingEngine.API.Module.Camera;
using TKingEngine.Mathematics.Albredo;
using TKingEngine.Mathematics.Albredo.Vector3;

namespace TKingEngine.Modules.Camera.Facade
{
    /// <summary>
    /// Public-facing camera access layer that hides camera ownership and implementation details.
    /// </summary>
    internal sealed class CameraFacade : ICamera
    {
        private readonly CameraManager manager;

        public CameraFacade(CameraManager manager)
        {
            this.manager = manager ?? throw new ArgumentNullException(nameof(manager));
        }

        public Vec3F<float> Position
        {
            get => ActiveCamera.Position;
            set => ActiveCamera.Position = value;
        }

        public Quat<float> Rotation
        {
            get => ActiveCamera.Rotation;
            set => ActiveCamera.Rotation = value;
        }

        public CameraProjection Projection
        {
            get => ActiveCamera.Projection;
            set => ActiveCamera.Projection = value;
        }

        public Mat4x4<float> ViewMatrix => ActiveCamera.ViewMatrix;

        public Mat4x4<float> ProjectionMatrix => ActiveCamera.ProjectionMatrix;

        public Mat4x4<float> ViewProjectionMatrix => ActiveCamera.ViewProjectionMatrix;

        public void SetEulerRotation(float yawRadians, float pitchRadians, float rollRadians)
            => ActiveCamera.SetEulerRotation(yawRadians, pitchRadians, rollRadians);

        private Camera ActiveCamera
            => manager.ActiveCamera
                ?? throw new InvalidOperationException("The camera manager has no active camera.");
    }
}
