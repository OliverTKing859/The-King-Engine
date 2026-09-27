namespace TKingEngine.Modules.Renderer.Config;

/// <summary>Renderer-owned execution configuration.</summary>
internal sealed record RendererConfig
{
    /// <summary>Target render opportunity rate. Zero leaves rendering uncapped.</summary>
    public double Hz { get; init; }
}
