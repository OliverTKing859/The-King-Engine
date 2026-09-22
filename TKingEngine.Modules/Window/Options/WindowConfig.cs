namespace TKingEngine.Modules.Window.Options;

/// <summary>Window-owned initial configuration.</summary>
internal sealed record WindowConfig
{
    /// <summary>Initial title supplied to the Window module.</summary>
    public string Title { get; init; } = "Game";
}
