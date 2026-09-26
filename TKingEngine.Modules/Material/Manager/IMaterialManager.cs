using TKingEngine.API.Module.Shader;
using TKingEngine.Internal.Core.Threading;

using MaterialData = TKingEngine.Modules.Material.Domain.Material;

namespace TKingEngine.Modules.Material.Manager
{
    internal interface IMaterialManager : IDisposable
    {
        void BindThreadingContext(IEngineThreadingContext threading);

        void RequireGameThread();

        MaterialData Create(string name, IShader shader);

        MaterialData? Get(string name);

        bool Remove(string name);
    }
}
