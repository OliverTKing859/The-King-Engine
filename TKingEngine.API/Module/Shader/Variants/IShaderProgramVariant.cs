namespace TKingEngine.API.Module.Shader;

public interface IShaderProgramVariant
{
    ShaderProgram Program { get; }
    ShaderProgramVariantId Id { get; }
    ShaderVariantConfiguration Configuration { get; }
    string? Label { get; }
    ShaderResourceStatus Status { get; }
    ShaderDiagnostics Diagnostics { get; }
    string CompositionFingerprint { get; }
}
