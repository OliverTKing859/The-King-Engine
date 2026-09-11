using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Texture;

namespace TKingEngine.Modules.Material.Domain
{
    internal sealed class Material
    {
        private readonly Dictionary<string, TKingEngine.API.Module.Material.MaterialParameter> parameters = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ITexture> textures = new(StringComparer.Ordinal);

        public Material(string name, IShader shader)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Material name cannot be null or whitespace.", nameof(name));
            Name = name;
            Shader = shader ?? throw new ArgumentNullException(nameof(shader));
        }

        public string Name { get; }
        public IShader Shader { get; }
        public IReadOnlyDictionary<string, TKingEngine.API.Module.Material.MaterialParameter> Parameters => parameters;
        public IReadOnlyDictionary<string, ITexture> Textures => textures;

        public void SetParameter(string name, TKingEngine.API.Module.Material.MaterialParameter value)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            parameters[name] = value;
        }

        public void SetTexture(string slot, ITexture texture)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(slot);
            textures[slot] = texture ?? throw new ArgumentNullException(nameof(texture));
        }

        public void SetTexture(string slot, ITexture texture, TextureFilter filter)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(slot);
            ArgumentNullException.ThrowIfNull(texture);
            texture.Filter = filter;
            textures[slot] = texture;
        }
    }
}
