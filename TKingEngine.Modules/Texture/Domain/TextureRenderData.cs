using TKingEngine.API.Module.Texture;

namespace TKingEngine.Modules.Texture.Domain;

/// <summary>Immutable logical texture data transferred from Game to the render owner.</summary>
internal sealed record TextureRenderData(Texture Texture, TextureFilter Filter);
