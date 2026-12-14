using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Texture;
using TKingEngine.Modules.Material.Manager;

using MaterialData = TKingEngine.Modules.Material.Domain.Material;

namespace TKingEngine.Modules.Material.Facade
{
    internal sealed class MaterialFacade : IMaterial, IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly IMaterialManager _manager;
        private readonly MaterialData?    _data;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public MaterialFacade(IMaterialManager manager, MaterialData? data = null)
        {
            this._manager = manager ?? throw new ArgumentNullException(nameof(manager));
            this._data    = data;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MATERIAL RESOURCE ACCESS
        // ════════════════════════════════════════════════════════════════════════════════
        public string Name => RequireData().Name;

        public IShader Shader => RequireData().Shader;
        public IShaderProgram? Program => RequireData().Program;
        public IShaderProgramVariant? Variant => RequireData().Variant;

        public IReadOnlyDictionary<string, MaterialParameter> Parameters => RequireData().Parameters;

        public IReadOnlyDictionary<string, ITexture> Textures
            => RequireData().Textures;

        public IReadOnlyDictionary<string, TextureSamplerSettings> TextureSampling
            => RequireData().TextureSampling;

        public void SetParameter(string name, MaterialParameter value)
            => RequireData().SetParameter(name, value);

        public void SetTexture(string slot, ITexture texture)
            => RequireData().SetTexture(slot, texture);

        public void SetTexture(
            string        slot,
            ITexture      texture,
            TextureFilter filter
            )
            => RequireData().SetTexture(
                slot,
                texture,
                filter
            );

        public void SetTexture(string slot, ITexture texture, TextureSamplerSettings settings)
            => RequireData().SetTexture(slot, texture, settings);

        // ════════════════════════════════════════════════════════════════════════════════
        // MATERIAL LIFECYCLE MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        public IMaterial Create(string name, IShader shader)
            => new MaterialFacade(_manager, _manager.Create(name, shader));

        public IMaterial Create(string name, IShaderProgram program)
            => new MaterialFacade(_manager, _manager.Create(name, program));

        public IMaterial Create(string name, IShaderProgramVariant variant)
            => new MaterialFacade(_manager, _manager.Create(name, variant));

        public IMaterial? Get(string name)
            => _manager.Get(name) is MaterialData material ? new MaterialFacade(_manager, material) : null;

        public bool Remove(string name) => _manager.Remove(name);

        public void Dispose() => _manager.Dispose();

        // ════════════════════════════════════════════════════════════════════════════════
        // MATERIAL RESOURCE HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        private MaterialData RequireData()
        {
            _manager.RequireGameThread();
            return _data ?? throw new InvalidOperationException("This material facade is a manager facade and not a material resource.");
        }
    }
}
