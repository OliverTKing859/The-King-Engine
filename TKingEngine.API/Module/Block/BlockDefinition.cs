using System.Collections.Frozen;
using TKingEngine.API.Resources;

namespace TKingEngine.API.Module.Block;

/// <summary>Immutable gameplay and visual references for one block type.</summary>
public sealed class BlockDefinition
{
    public ResourceId Id { get; }
    public bool Solid { get; }
    public bool Opaque { get; }
    public bool Replaceable { get; }
    public string RenderType { get; }
    public string Collision { get; }
    public string Occlusion { get; }
    public ResourceId? Model { get; }
    public IReadOnlyDictionary<string, ResourceId> Materials { get; }

    public BlockDefinition(ResourceId id, bool solid, bool opaque, bool replaceable,
        string renderType, string collision, string occlusion, ResourceId? model,
        IReadOnlyDictionary<string, ResourceId>? materials = null)
    {
        if (!id.IsValid) throw new ArgumentException("Block ID must be valid.", nameof(id));
        ArgumentException.ThrowIfNullOrWhiteSpace(renderType);
        ArgumentException.ThrowIfNullOrWhiteSpace(collision);
        ArgumentException.ThrowIfNullOrWhiteSpace(occlusion);
        if (model is { IsValid: false }) throw new ArgumentException("Model ID must be valid.", nameof(model));
        if (materials is not null && materials.Any(p => string.IsNullOrWhiteSpace(p.Key) || !p.Value.IsValid))
            throw new ArgumentException("Material slots and IDs must be valid.", nameof(materials));
        Id = id;
        Solid = solid;
        Opaque = opaque;
        Replaceable = replaceable;
        RenderType = renderType;
        Collision = collision;
        Occlusion = occlusion;
        Model = model;
        Materials = (materials ?? new Dictionary<string, ResourceId>()).ToFrozenDictionary(StringComparer.Ordinal);
    }
}
