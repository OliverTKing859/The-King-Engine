using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Texture;
using TKingEngine.Modules.Material.Domain;
using MaterialData = TKingEngine.Modules.Material.Domain.Material;

namespace TKingEngine.Modules.Material.Manager
{
    internal interface IMaterialManager : IDisposable
    {
        MaterialData Create(string name, IShader shader);

        MaterialData? Get(string name);

        bool Remove(string name);
    }
}
