using TKingEngine.API.Resources;

namespace TKingEngine.API.Module.Texture;

/// <summary>Maps a logical texture identity to an explicitly mounted asset path.</summary>
public sealed record TextureDefinition(ResourceId Id, string AssetPath);
