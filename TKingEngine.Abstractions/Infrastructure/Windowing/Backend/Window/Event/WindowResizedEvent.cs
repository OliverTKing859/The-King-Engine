namespace TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Window.Event
{
    /// <summary>
    /// Published on the engine event bus whenever the native window is resized.
    /// GPU-agnostic DTO — carries only pixel dimensions.
    /// </summary>
    public readonly struct WindowResizedEvent
    {
        /// <summary>New framebuffer width in pixels.</summary>
        public uint Width { get; init; }

        /// <summary>New framebuffer height in pixels.</summary>
        public uint Height { get; init; }
    }
}
