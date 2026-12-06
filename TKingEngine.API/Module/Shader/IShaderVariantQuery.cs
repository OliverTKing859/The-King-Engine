namespace TKingEngine.API.Module.Shader;

public interface IShaderVariantQuery
{
    bool TryGetVariant(ShaderProgramVariantId id, out ShaderProgramVariant variant);
}
