using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Texture;

namespace TKingEngine.API.Module.Material
{
    /// <summary>
    ///     Public material abstraction for the game.
    /// </summary>
    public interface IMaterial
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // MATERIAL STATE
        // ════════════════════════════════════════════════════════════════════════════════
        string  Name   { get; }

        IShader Shader { get; }

        IShaderProgram? Program => null;

        IShaderProgramVariant? Variant => null;

        IReadOnlyDictionary<string, MaterialParameter> Parameters { get; }

        IReadOnlyDictionary<string, ITexture>          Textures   { get; }

        /// <summary>Per-slot sampler profiles; slots without an entry use the texture's legacy filter.</summary>
        IReadOnlyDictionary<string, TextureSamplerSettings> TextureSampling
            => new Dictionary<string, TextureSamplerSettings>(StringComparer.Ordinal);

        // ════════════════════════════════════════════════════════════════════════════════
        // MATERIAL MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        void SetParameter(string name, MaterialParameter value);

        void SetTexture(string slot, ITexture texture);

        void SetTexture(
            string        slot,
            ITexture      texture,
            TextureFilter filter
            );

        /// <summary>Assigns a texture and a slot-local sampler profile without mutating the shared texture.</summary>
        void SetTexture(
            string                 slot,
            ITexture               texture,
            TextureSamplerSettings settings
            )
            => SetTexture(
                slot,
                texture,
                settings.MinificationFilter
                );

        IMaterial Create(string name, IShader shader);

        IMaterial Create(string name, IShaderProgram program)
            => throw new NotSupportedException(
                "Program-backed materials are not supported by this material implementation."
                );

        IMaterial Create(string name, IShaderProgramVariant variant)
            => throw new NotSupportedException(
                "Variant-backed materials are not supported by this material implementation."
                );

        IMaterial? Get(string name);

        bool Remove(string name);
    }
}
