namespace TKingEngine.Modules.Graphics.Options;

/// <summary>Graphics-owned presentation settings.</summary>
internal sealed record GraphicsSettings
{
    public bool VSync { get; init; } = true;
}
