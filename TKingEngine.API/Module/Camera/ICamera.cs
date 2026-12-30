using TKingEngine.Mathematics.Albredo;
using TKingEngine.Mathematics.Albredo.Vector3;

namespace TKingEngine.API.Module.Camera
{
    /// <summary>
    /// Public, backend-neutral contract for an input-independent 3D camera.
    /// </summary>
    public interface ICamera
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CAMERA STATE
        // ════════════════════════════════════════════════════════════════════════════════
        Vec3F<float> Position { get; set; }

        Quat<float>  Rotation { get; }

        /// <summary>Gets or sets whether explicit roll operations are allowed for this camera.</summary>
        bool AllowRoll { get; set; }

        CameraProjection Projection { get; set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CAMERA TRANSFORMATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>Updates the projection aspect ratio from a neutral render extent.</summary>
        void SetAspectRatio(float aspectRatio);

        Mat4x4<float> ViewMatrix           { get; }

        Mat4x4<float> ProjectionMatrix     { get; }

        Mat4x4<float> ViewProjectionMatrix { get; }

        /// <summary>Translates the camera by a world-space displacement.</summary>
        void Move(Vec3F<float> displacement);

        /// <summary>Rotates the camera around the defined Y axis by radians.</summary>
        void RotateYaw(float radians);

        /// <summary>Rotates the camera around its defined X axis by radians.</summary>
        void RotatePitch(float radians);

        /// <summary>Rotates the camera around its defined Z axis by radians.</summary>
        void RotateRoll(float radians);

        /// <summary>Moves the camera along its current forward direction.</summary>
        void MoveForward(float distance);

        /// <summary>Moves the camera along its current right direction.</summary>
        void MoveRight(float distance);

        /// <summary>Moves the camera along its current up direction.</summary>
        void MoveUp(float distance);

        /// <summary>
        /// Sets yaw, pitch, and roll in radians using the mathematics layer's Euler convention.
        /// </summary>
        void SetEulerRotation(
            float yawRadians,
            float pitchRadians,
            float rollRadians
            );
    }
}
