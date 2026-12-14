using System.Collections.Frozen;
using TKingEngine.API.Resources;

namespace TKingEngine.API.Module.Material;

/// <summary>Content definition, independent of the mutable render-facing material.</summary>
public sealed class MaterialDefinition
{
    public ResourceId Id { get; }
    public string RenderLayer { get; }
    public IReadOnlyDictionary<string, ResourceId> Textures { get; }

    public MaterialDefinition(ResourceId id, string renderLayer, IReadOnlyDictionary<string, ResourceId> textures)
    {
        if (!id.IsValid) throw new ArgumentException("Material ID must be valid.", nameof(id));
        ArgumentException.ThrowIfNullOrWhiteSpace(renderLayer);
        ArgumentNullException.ThrowIfNull(textures);
        if (textures.Any(p => string.IsNullOrWhiteSpace(p.Key) || !p.Value.IsValid))
            throw new ArgumentException("Texture slots and IDs must be valid.", nameof(textures));
        Id = id;
        RenderLayer = renderLayer;
        Textures = textures.ToFrozenDictionary(StringComparer.Ordinal);
    }
}
