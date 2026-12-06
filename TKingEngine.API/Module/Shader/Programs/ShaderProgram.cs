namespace TKingEngine.API.Module.Shader;

public sealed class ShaderProgram : IShaderProgram
{
    internal ShaderProgram(
        ShaderProgramId id,
        ShaderProgramKind kind,
        string? label,
        IReadOnlyDictionary<ShaderStageKind, ShaderStageSource> stages,
        string? compositionFingerprint = null,
        IReadOnlyDictionary<ShaderStageKind, string>? artifactIds = null)
    {
        Id = id;
        Kind = kind;
        Label = label;
        Stages = new System.Collections.ObjectModel.ReadOnlyDictionary<ShaderStageKind, ShaderStageSource>(
            new Dictionary<ShaderStageKind, ShaderStageSource>(stages));
        CompositionFingerprint = compositionFingerprint ?? string.Empty;
        RuntimeArtifactIds = new System.Collections.ObjectModel.ReadOnlyDictionary<ShaderStageKind, string>(
            new Dictionary<ShaderStageKind, string>(artifactIds ?? new Dictionary<ShaderStageKind, string>()));
    }

    public ShaderProgramId Id { get; }
    public ShaderProgramKind Kind { get; }
    public string? Label { get; }
    public IReadOnlyDictionary<ShaderStageKind, ShaderStageSource> Stages { get; }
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
