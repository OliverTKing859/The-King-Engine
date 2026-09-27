namespace TKingEngine.Modules.Graphics.Config.State;

/// <summary>Graphics-owned desired configuration.</summary>
internal sealed class GraphicsConfigState
{
    public bool VSync { get; private set; } = true;

    public void Set(bool vsync) => VSync = vsync;
}
