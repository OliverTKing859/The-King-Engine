using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Shader;
using TKingEngine.Modules.Material.Manager;
using TKingEngine.Modules.Material.Domain;
using MaterialData = TKingEngine.Modules.Material.Domain.Material;

namespace TKingEngine.Modules.Material.Facade
{
    internal sealed class MaterialFacade : IMaterial, IDisposable
    {
        private readonly IMaterialManager manager;
        private readonly MaterialData? data;

        public MaterialFacade(IMaterialManager manager, MaterialData? data = null)
        {
            this.manager = manager ?? throw new ArgumentNullException(nameof(manager));
            this.data = data;
        }

        public string Name => RequireData().Name;

        public IShader Shader => RequireData().Shader;

        public IReadOnlyDictionary<string, MaterialParameter> Parameters => RequireData().Parameters;

        public IReadOnlyDictionary<string, TKingEngine.API.Module.Texture.ITexture> Textures
            => RequireData().Textures;

        public void SetParameter(string name, MaterialParameter value)
            => RequireData().SetParameter(name, value);

        public void SetTexture(string slot, TKingEngine.API.Module.Texture.ITexture texture)
            => RequireData().SetTexture(slot, texture);

        public void SetTexture(
            string slot,
            TKingEngine.API.Module.Texture.ITexture texture,
            TKingEngine.API.Module.Texture.TextureFilter filter)
            => RequireData().SetTexture(slot, texture, filter);

        public IMaterial Create(string name, IShader shader)
            => new MaterialFacade(manager, manager.Create(name, shader));

        public IMaterial? Get(string name)
            => manager.Get(name) is MaterialData material ? new MaterialFacade(manager, material) : null;

        public bool Remove(string name) => manager.Remove(name);

        public void Dispose() => manager.Dispose();

        private MaterialData RequireData()
            => data ?? throw new InvalidOperationException("This material facade is a manager facade and not a material resource.");
    }
}
