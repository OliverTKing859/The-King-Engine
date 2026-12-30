namespace TKingEngine.API.Module.Shader;

public interface IShaderProgramRegistration
{
    ShaderRegistrationResult<IShaderProgram> RegisterGraphicsProgram(
        GraphicsShaderProgramDefinition definition
        );

    ShaderRegistrationResult<IShaderProgram> RegisterComputeProgram(
        ComputeShaderProgramDefinition definition
        );
}
