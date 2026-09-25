using TKingEngine.API.Module.Texture.Format;

namespace TKingEngine.API.Module.Texture
{
    /// <summary>
    /// Public game-facing texture resource.
    /// </summary>
    public interface ITexture
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // TEXTURE DESCRIPTION
        // ════════════════════════════════════════════════════════════════════════════════
        string Name   { get; }

        uint   Width  { get; }

        uint   Height { get; }


        TextureFormat Format    { get; }

        uint          MipLevels { get; }

        TextureFilter Filter    { get; set; }
    }
}
