namespace TKingEngine.API.Module.Shader;

public interface IShaderVariantRegistration
{
    ShaderRegistrationResult<IShaderProgramVariant> RegisterVariant(
        ShaderProgramVariantDefinition definition
        );
}
