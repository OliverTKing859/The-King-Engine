using TKingEngine.API.Module.Window;

using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Window.State;

/// <summary>Immutable Window state safely read by Game while Platform owns the native Window.</summary>
internal sealed record WindowSnapshot(
    Vec2I<int> Size,
    WindowMode Mode,
    bool       IsFocused,
    bool       IsMinimized
    );
