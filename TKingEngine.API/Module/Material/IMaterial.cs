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

        IMaterial Create(string name, IShader shader);

        IMaterial Create(string name, IShaderProgram program)
            => throw new NotSupportedException("Program-backed materials are not supported by this material implementation.");

        IMaterial Create(string name, IShaderProgramVariant variant)
            => throw new NotSupportedException("Variant-backed materials are not supported by this material implementation.");

        IMaterial? Get(string name);

        bool Remove(string name);
    }
}
