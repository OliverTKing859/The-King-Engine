using TKingEngine.API.Module.Shader;

namespace TKingEngine.Modules.Shader.Loader
{
    internal interface IShaderLoader
    {
        IShader Load(string assetPath);
    }
}
