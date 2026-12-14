using TKingEngine.API.Module.Texture;

namespace TKingEngine.Composition.Modules.Contracts.Rendering;

/// <summary>Immutable logical texture data transferred from Game to the render owner.</summary>
internal sealed record TextureRenderData(Texture Texture, TextureSamplerSettings Settings)
{
    public TextureFilter Filter => Settings.MinificationFilter;
}
