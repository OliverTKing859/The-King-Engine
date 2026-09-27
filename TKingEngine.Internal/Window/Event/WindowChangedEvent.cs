using TKingEngine.API.Module.Window;

using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Internal.Window.Event
{
    /// <summary>Engine notification that a window's client presentation changed.</summary>
    public readonly struct WindowChangedEvent
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowId   WindowId     { get; init; }
        public Vec2I<int> ClientExtent { get; init; }
        public bool       IsMinimized  { get; init; }
    }
}
