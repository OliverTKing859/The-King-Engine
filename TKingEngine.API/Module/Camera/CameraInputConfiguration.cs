namespace TKingEngine.API.Module.Camera
{
    /// <summary>
    /// Game-facing camera input behavior settings supplied by the engine configuration.
    /// </summary>
    public sealed record CameraInputConfiguration
    {
        public bool InvertX { get; init; }

        public bool InvertY { get; init; }
    }
}
