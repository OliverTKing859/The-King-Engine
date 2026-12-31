namespace TKingEngine.API.Module.Shader;

public sealed record GraphicsShaderProgramDefinition(
    ShaderProgramId                   Id,
    ShaderStageSource                 Vertex,
    ShaderStageSource                 Fragment,
    IReadOnlyList<ShaderStageSource>? OptionalStages = null,
    string?                           Label          = null,
    ShaderCompilationConfiguration?   Configuration  = null
    );
