using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Texture;

using MaterialParameter = TKingEngine.API.Module.Material.MaterialParameter;

namespace TKingEngine.Modules.Material.Domain
{
    internal sealed class Material
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly Dictionary<string, MaterialParameter> parameters = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ITexture>         textures   = new(StringComparer.Ordinal);

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public string   Name       { get; }
        public IShader  Shader     { get; }
        public IReadOnlyDictionary<string, MaterialParameter> Parameters => parameters;
        public IReadOnlyDictionary<string, ITexture>          Textures   => textures;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public Material(string name, IShader shader)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Material name cannot be null or whitespace.", nameof(name));

            Name   = name;
            Shader = shader ?? throw new ArgumentNullException(nameof(shader));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MATERIAL PARAMETER AND TEXTURE CONFIGURATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void SetParameter(string name, MaterialParameter value)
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
