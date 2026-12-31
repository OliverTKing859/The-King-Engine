namespace TKingEngine.API.Module.Shader;

public interface IShaderProgramQuery
{
    bool TryGetProgram(ShaderProgramId id, out IShaderProgram program);
}
