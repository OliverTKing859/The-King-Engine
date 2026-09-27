using TKingEngine.API.Module.Shader;
using TKingEngine.Modules.Shader.Asset;

namespace TKingEngine.Modules.Shader.Manager
{
    internal interface IShaderManager : IDisposable
    {
        void Register(string path, ShaderData shader);

        ShaderData? Get(string path);

        bool Remove(string path);
    }
}
