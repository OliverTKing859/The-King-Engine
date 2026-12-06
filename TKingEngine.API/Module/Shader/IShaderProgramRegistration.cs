namespace TKingEngine.API.Module.Shader;

public interface IShaderProgramRegistration
{
    ShaderRegistrationResult<ShaderProgram> RegisterGraphicsProgram(
        GraphicsShaderProgramDefinition definition);

    ShaderRegistrationResult<ShaderProgram> RegisterComputeProgram(
        ComputeShaderProgramDefinition definition);
}
