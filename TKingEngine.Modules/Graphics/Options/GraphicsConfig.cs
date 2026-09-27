namespace TKingEngine.Modules.Graphics.Options;

/// <summary>Graphics-owned structural configuration.</summary>
internal sealed record GraphicsConfig
{
    /// <summary>Selected graphics backend name during composition.</summary>
    public string Backend { get; init; } = "Vulkan";
}
