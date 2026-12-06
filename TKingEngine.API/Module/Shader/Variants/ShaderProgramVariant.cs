namespace TKingEngine.API.Module.Shader;

public sealed class ShaderProgramVariant : IShaderProgramVariant
{
    internal ShaderProgramVariant(
        ShaderProgram program,
        ShaderProgramVariantId id,
        ShaderVariantConfiguration configuration,
        string? label,
        IReadOnlyDictionary<ShaderStageKind, string>? artifactIds = null,
        string? compositionFingerprint = null)
    {
        Program = program;
        Id = id;
        Configuration = configuration;
        Label = label;
        CompositionFingerprint = compositionFingerprint ?? string.Empty;
        RuntimeArtifactIds = new System.Collections.ObjectModel.ReadOnlyDictionary<ShaderStageKind, string>(
            new Dictionary<ShaderStageKind, string>(artifactIds ?? new Dictionary<ShaderStageKind, string>()));
    }

    public ShaderProgram Program { get; }
    public ShaderProgramVariantId Id { get; }
    public ShaderVariantConfiguration Configuration { get; }
    public string? Label { get; }
    public ShaderResourceStatus Status { get; internal set; } = ShaderResourceStatus.Active;
    public ShaderDiagnostics Diagnostics { get; internal set; } = ShaderDiagnostics.Empty;
    public string CompositionFingerprint { get; internal set; }

    internal IReadOnlyDictionary<ShaderStageKind, string> RuntimeArtifactIds { get; private set; }

    internal void UpdateRuntime(
        string fingerprint,
        IReadOnlyDictionary<ShaderStageKind, string> artifactIds,
        ShaderResourceStatus status = ShaderResourceStatus.Active,
        ShaderDiagnostics? diagnostics = null)
    {
        CompositionFingerprint = fingerprint;
        RuntimeArtifactIds = new System.Collections.ObjectModel.ReadOnlyDictionary<ShaderStageKind, string>(
            new Dictionary<ShaderStageKind, string>(artifactIds));
        Status = status;
        Diagnostics = diagnostics ?? ShaderDiagnostics.Empty;
    }
}
