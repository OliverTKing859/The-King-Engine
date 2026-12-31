namespace TKingEngine.API.Module.Shader;

public sealed record ShaderProgramVariantDefinition(
    ShaderProgramId            ProgramId,
    ShaderProgramVariantId     VariantId,
    ShaderVariantConfiguration Configuration,
    string?                    Label = null
    );
