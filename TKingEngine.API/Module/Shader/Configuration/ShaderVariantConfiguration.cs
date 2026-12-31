namespace TKingEngine.API.Module.Shader;

public sealed record ShaderVariantConfiguration(
    IReadOnlyDictionary<string, string>? Defines = null
    )
{
    public IReadOnlyDictionary<string, string> Values { get; } =
        new System.Collections.ObjectModel.ReadOnlyDictionary<string, string>(
            new Dictionary<string, string>(Defines ?? new Dictionary<string, string>(), StringComparer.Ordinal)
            );
}
