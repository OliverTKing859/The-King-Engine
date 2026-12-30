namespace TKingEngine.API.Module.Camera
{
    /// <summary>
    /// Backend-neutral projection parameters expressed in radians and world units.
    /// </summary>
    public readonly record struct CameraProjection
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public CameraProjectionType ProjectionType { get; }

        public float FieldOfViewRadians { get; }

        public float AspectRatio        { get; }

        public float NearPlane          { get; }

        public float FarPlane           { get; }

        public float OrthographicLeft   { get; }

        public float OrthographicRight  { get; }

        public float OrthographicBottom { get; }

        public float OrthographicTop    { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public CameraProjection(
            float fieldOfViewRadians,
            float aspectRatio,
            float nearPlane,
            float farPlane
            )
        {
            if (fieldOfViewRadians <= 0f || fieldOfViewRadians >= MathF.PI)
                throw new ArgumentOutOfRangeException(nameof(fieldOfViewRadians));

            if (aspectRatio <= 0f)
                throw new ArgumentOutOfRangeException(nameof(aspectRatio));

            if (nearPlane <= 0f)
                throw new ArgumentOutOfRangeException(nameof(nearPlane));

            if (farPlane <= nearPlane)
                throw new ArgumentOutOfRangeException(nameof(farPlane));

            ProjectionType      = CameraProjectionType.Perspective;

            FieldOfViewRadians = fieldOfViewRadians;
            AspectRatio        = aspectRatio;
            NearPlane          = nearPlane;
            FarPlane           = farPlane;
        }

        private CameraProjection(
            float left,
            float right,
            float bottom,
            float top,
            float nearPlane,
            float farPlane
            )
        {
            if (left >= right)
                throw new ArgumentOutOfRangeException(nameof(left));

            if (bottom >= top)
                throw new ArgumentOutOfRangeException(nameof(bottom));

            if (nearPlane <= 0f)
                throw new ArgumentOutOfRangeException(nameof(nearPlane));

            if (farPlane <= nearPlane)
                throw new ArgumentOutOfRangeException(nameof(farPlane));

            ProjectionType = CameraProjectionType.Orthographic;

            OrthographicLeft    = left;
            OrthographicRight   = right;
            OrthographicBottom  = bottom;
            OrthographicTop     = top;
            NearPlane           = nearPlane;
            FarPlane            = farPlane;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PROJECTION FACTORIES
        // ════════════════════════════════════════════════════════════════════════════════
        public static CameraProjection Perspective(
            float fieldOfViewRadians,
            float aspectRatio,
            float nearPlane,
            float farPlane
            )
            => new(
                fieldOfViewRadians,
                aspectRatio,
                nearPlane,
                farPlane
                );

        public static CameraProjection Orthographic(
            float left,
            float right,
            float bottom,
            float top,
            float nearPlane,
            float farPlane
            )
            => new(
                left,
                right,
                bottom,
                top,
                nearPlane,
                farPlane
                );

        public static CameraProjection Default
            => new(MathF.PI / 3f,
                16f / 9f,
                0.1f,
                1000f
            );
    }
}
