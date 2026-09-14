namespace TKingEngine.API.Module.Camera
{
    /// <summary>
    /// Backend-neutral perspective projection parameters expressed in radians and world units.
    /// </summary>
    public readonly record struct CameraProjection
    {
        public CameraProjection(
            float fieldOfViewRadians,
            float aspectRatio,
            float nearPlane,
            float farPlane)
        {
            if (fieldOfViewRadians <= 0f || fieldOfViewRadians >= MathF.PI)
                throw new ArgumentOutOfRangeException(nameof(fieldOfViewRadians));
            if (aspectRatio <= 0f)
                throw new ArgumentOutOfRangeException(nameof(aspectRatio));
            if (nearPlane <= 0f)
                throw new ArgumentOutOfRangeException(nameof(nearPlane));
            if (farPlane <= nearPlane)
                throw new ArgumentOutOfRangeException(nameof(farPlane));

            FieldOfViewRadians = fieldOfViewRadians;
            AspectRatio = aspectRatio;
            NearPlane = nearPlane;
            FarPlane = farPlane;
        }

        public float FieldOfViewRadians { get; }

        public float AspectRatio { get; }

        public float NearPlane { get; }

        public float FarPlane { get; }

        public static CameraProjection Default
            => new(
                MathF.PI / 3f,
                16f / 9f,
                0.1f,
                1000f);
    }
}
