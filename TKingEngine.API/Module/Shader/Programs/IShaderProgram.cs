namespace TKingEngine.API.Module.Shader;

public interface IShaderProgram
{
    ShaderProgramId Id { get; }
    ShaderProgramKind Kind { get; }
    string? Label { get; }
    IReadOnlyDictionary<ShaderStageKind, ShaderStageSource> Stages { get; }
    ShaderResourceStatus Status { get; }
    ShaderDiagnostics Diagnostics { get; }
    string CompositionFingerprint { get; }
}
