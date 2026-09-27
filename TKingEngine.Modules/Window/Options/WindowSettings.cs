using TKingEngine.API.Module.Window;

namespace TKingEngine.Modules.Window.Options;

/// <summary>Window-owned values that may participate in runtime changes.</summary>
internal sealed record WindowSettings
{
    public int Width { get; init; } = 1280;

    public int Height { get; init; } = 720;

    public WindowMode Mode { get; init; } = WindowMode.Windowed;

    public bool Resizable { get; init; } = true;
}
