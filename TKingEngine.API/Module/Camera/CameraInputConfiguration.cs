namespace TKingEngine.API.Module.Camera
{
    /// <summary>
    /// Game-facing camera input behavior settings supplied by the engine configuration.
    /// </summary>
    public sealed record CameraInputConfiguration
    {
        public bool InvertMouseX { get; init; }

        public bool InvertMouseY { get; init; }
    }
}
