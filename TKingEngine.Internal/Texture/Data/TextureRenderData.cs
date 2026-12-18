using TKingEngine.API.Module.Texture;

namespace TKingEngine.Internal.Texture.Data;

/// <summary>Immutable logical texture data transferred from Game to the render owner.</summary>
internal sealed record TextureRenderData(Texture Texture, TextureSamplerSettings Settings)
{
    public TextureFilter Filter => Settings.MinificationFilter;
}
