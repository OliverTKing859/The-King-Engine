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
        private readonly Dictionary<string, MaterialParameter> _parameters = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ITexture>         _textures   = new(StringComparer.Ordinal);
        private readonly Dictionary<string, TextureSamplerSettings> _textureSampling = new(StringComparer.Ordinal);

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public string   Name       { get; }
        public IShader  Shader     { get; }
        public IShaderProgram? Program { get; }
        public IShaderProgramVariant? Variant { get; }
        public IReadOnlyDictionary<string, MaterialParameter> Parameters => _parameters;
        public IReadOnlyDictionary<string, ITexture>          Textures   => _textures;
        public IReadOnlyDictionary<string, TextureSamplerSettings> TextureSampling => _textureSampling;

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

        public Material(string name, IShaderProgram program, IShader shaderOwner)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Material name cannot be null or whitespace.", nameof(name));
            Name = name;
            Program = program ?? throw new ArgumentNullException(nameof(program));
            Shader = new ProgramShaderAdapter(program, shaderOwner);
        }

        public Material(string name, IShaderProgramVariant variant, IShader shaderOwner)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Material name cannot be null or whitespace.", nameof(name));
            Name = name;
            Variant = variant ?? throw new ArgumentNullException(nameof(variant));
            Program = variant.Program;
            Shader = new ProgramShaderAdapter(variant.Program, shaderOwner);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // MATERIAL PARAMETER AND TEXTURE CONFIGURATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void SetParameter(string name, MaterialParameter value)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            _parameters[name] = value;
        }

        private sealed class ProgramShaderAdapter : IShader
        {
            private readonly IShaderProgram _program;
            private readonly IShader _owner;
            public ProgramShaderAdapter(IShaderProgram program, IShader owner) { _program = program; _owner = owner; }
            public string Path => _program.Stages.TryGetValue(ShaderStageKind.Vertex, out ShaderStageSource? source)
                ? source.Path : string.Empty;
            public string EntryPoint => _program.Stages.TryGetValue(ShaderStageKind.Vertex, out ShaderStageSource? source)
                ? source.EntryPoint : "main";
            public ShaderRegistrationResult<ShaderProgram> RegisterGraphicsProgram(GraphicsShaderProgramDefinition definition) => _owner.RegisterGraphicsProgram(definition);
            public ShaderRegistrationResult<ShaderProgram> RegisterComputeProgram(ComputeShaderProgramDefinition definition) => _owner.RegisterComputeProgram(definition);
            public bool TryGetProgram(ShaderProgramId id, out ShaderProgram program) => _owner.TryGetProgram(id, out program);
            public ShaderRegistrationResult<ShaderProgramVariant> RegisterVariant(ShaderProgramVariantDefinition definition) => _owner.RegisterVariant(definition);
            public bool TryGetVariant(ShaderProgramVariantId id, out ShaderProgramVariant variant) => _owner.TryGetVariant(id, out variant);
            public ShaderDiagnostics GetDiagnostics(ShaderResourceId resource) => _owner.GetDiagnostics(resource);
        }

        public void SetTexture(string slot, ITexture texture)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(slot);
            _textures[slot] = texture ?? throw new ArgumentNullException(nameof(texture));
            _textureSampling.Remove(slot);
        }

        public void SetTexture(string slot, ITexture texture, TextureFilter filter)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(slot);
            SetTexture(slot, texture, TextureSamplerSettings.FromLegacyFilter(filter));
        }

        public void SetTexture(string slot, ITexture texture, TextureSamplerSettings settings)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(slot);
            ArgumentNullException.ThrowIfNull(texture);
            ArgumentNullException.ThrowIfNull(settings);
            _textures[slot] = texture;
            _textureSampling[slot] = settings;
        }
    }
}
