namespace TKingEngine.Modules.Input.Options;

/// <summary>Input-owned startup configuration for physical device creation.</summary>
internal sealed record InputConfig
{
    public bool EnableKeyboard { get; init; } = true;

    public bool EnableMouse { get; init; } = true;

    public bool EnableGamepad { get; init; }
}
