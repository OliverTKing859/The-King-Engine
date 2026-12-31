using TKingEngine.API.Module.Shader;

using TKingEngine.Internal.Core.Threading;

using MaterialData = TKingEngine.Modules.Material.Domain.Material;

namespace TKingEngine.Modules.Material.Manager
{
    internal interface IMaterialManager : IDisposable
    {
        void BindThreadingContext(IEngineThreadingContext threading);

        void RequireGameThread();
        void AttachShader(IShader shader);

        MaterialData Create(string name, IShader shader);
        MaterialData Create(string name, IShaderProgram program);
        MaterialData Create(string name, IShaderProgramVariant variant);

        MaterialData? Get(string name);

        bool Remove(string name);
    }
}
