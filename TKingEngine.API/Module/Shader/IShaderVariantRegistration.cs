namespace TKingEngine.API.Module.Shader;

public interface IShaderVariantRegistration
{
    ShaderRegistrationResult<ShaderProgramVariant> RegisterVariant(
        ShaderProgramVariantDefinition definition);
}
