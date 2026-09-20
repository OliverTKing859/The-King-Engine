using TKingEngine.API.Module.Window;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Internal.Window.Event
{
    /// <summary>Engine notification that a window's client presentation changed.</summary>
    internal readonly struct WindowChangedEvent
    {
        public WindowId WindowId { get; init; }
        public Vec2I<int> ClientExtent { get; init; }
        public bool IsMinimized { get; init; }
    }
}
