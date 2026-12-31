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
        // CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════
        private const float MaxPitchRadians = 89f * MathF.PI / 180f;
        private const float RollReturnRate  = 5f;

        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private Vec3F<float>     _position;
        private Quat<float>      _rotation   = Quat<float>.Identity;
        private CameraProjection _projection = CameraProjection.Default;

        private bool _allowRoll;

        private float _yawRadians;
        private float _pitchRadians;
        private float _rollRadians;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public Vec3F<float> Position
        {
            get => _position;
            set => _position = value;
        }

        public Quat<float> Rotation
        {
            get => _rotation;
        }

        public bool AllowRoll
        {
            get => _allowRoll;
            set
            {
                bool wasAllowed = _allowRoll;

                _allowRoll = value;

                if (!_allowRoll && !wasAllowed)
                    _rollRadians = 0f;

                UpdateRotation();
            }
        }

        public CameraProjection Projection
        {
            get => _projection;
            set => _projection = value;
        }

        public Mat4x4<float> ViewMatrix
        {
            get
            {
                Vec3F<float> forward = _rotation.RotateVector(-Vec3F<float>.UnitZ);
                Vec3F<float> up      = _rotation.RotateVector( Vec3F<float>.UnitY);

                return Mat4x4<float>.CreateLookAt(
                    _position,
                    _position + forward,
                    up
                    );
            }
        }

        public Mat4x4<float> ProjectionMatrix
            => _projection.ProjectionType == CameraProjectionType.Perspective
                ? Mat4x4<float>.CreatePerspective(
                    _projection.FieldOfViewRadians,
                    _projection.AspectRatio,
                    _projection.NearPlane,
                    _projection.FarPlane
                    )
                : Mat4x4<float>.CreateOrthographic(
                    _projection.OrthographicLeft,
                    _projection.OrthographicRight,
                    _projection.OrthographicBottom,
                    _projection.OrthographicTop,
                    _projection.NearPlane,
                    _projection.FarPlane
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

            if (_projection.ProjectionType == CameraProjectionType.Perspective)
            {
                _projection = CameraProjection.Perspective(
                    _projection.FieldOfViewRadians,
                    aspectRatio,
                    _projection.NearPlane,
                    _projection.FarPlane
                    );
            }
        }

        internal void Update(double deltaTime)
        {
            if (_allowRoll || MathF.Abs(_rollRadians) <= 0.0001f)
                return;

            float delta =  Math.Max(0f, (float)deltaTime);
            _rollRadians *= MathF.Exp(-RollReturnRate * delta);

            if (MathF.Abs(_rollRadians) <= 0.0001f)
                _rollRadians = 0f;

            UpdateRotation();
        }

        public void Move(Vec3F<float> displacement)
            => _position += displacement;

        public void RotateYaw(float radians)
        {
            _yawRadians += radians;
            UpdateRotation();
        }

        public void RotatePitch(float radians)
        {
            _pitchRadians = Math.Clamp(
                _pitchRadians + radians,
                -MaxPitchRadians,
                MaxPitchRadians
                );

            UpdateRotation();
        }

        public void RotateRoll(float radians)
        {
            if (!_allowRoll)
                return;

            _rollRadians += radians;

            UpdateRotation();
        }

        public void MoveForward(float distance)
            => _position += _rotation.RotateVector(-Vec3F<float>.UnitZ) * distance;

        public void MoveRight(float distance)
            => _position += _rotation.RotateVector( Vec3F<float>.UnitX) * distance;

        public void MoveUp(float distance)
            => _position += _rotation.RotateVector( Vec3F<float>.UnitY) * distance;

        public void SetEulerRotation(
            float yawRadians,
            float pitchRadians,
            float rollRadians
            )
        {
            this._yawRadians   = yawRadians;
            this._pitchRadians = Math.Clamp(
                pitchRadians,
                -MaxPitchRadians,
                MaxPitchRadians
                );
            this._rollRadians = _allowRoll ? rollRadians : 0f;

            UpdateRotation();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private void UpdateRotation()
            => _rotation = Quat<float>.FromEuler(
                _yawRadians,
                _pitchRadians,
                _allowRoll ? _rollRadians : 0f
                );
    }
}
