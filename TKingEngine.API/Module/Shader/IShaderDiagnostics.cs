namespace TKingEngine.API.Module.Shader;

public interface IShaderDiagnostics
{
    ShaderDiagnostics GetDiagnostics(ShaderResourceId resource);
}
