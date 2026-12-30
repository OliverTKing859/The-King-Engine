namespace TKingEngine.API.Module.Shader;

public sealed record ComputeShaderProgramDefinition(
    ShaderProgramId                 Id,
    ShaderStageSource               Compute,
    string?                         Label = null,
    ShaderCompilationConfiguration? Configuration = null
    );
