namespace TKingEngine.Neutral.Graphics.Shader.Pipeline;

/// <summary>
///     Backend-neutral workgroup size requirement of a compute pipeline; null components
///     mark dimensions that are resolved at dispatch time.
/// </summary>
public sealed record GraphicsWorkgroupRequirements(
    int? X,
    int? Y,
    int? Z,
    bool IsSpecializationDependent = false
    )
{
    public bool IsValid
        => X is null or > 0
        && Y is null or > 0
        && Z is null or > 0;
}
