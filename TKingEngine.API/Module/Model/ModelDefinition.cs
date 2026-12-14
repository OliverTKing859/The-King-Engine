using System.Collections.Frozen;
using TKingEngine.API.Resources;

namespace TKingEngine.API.Module.Model;

/// <summary>The six directions of an axis-aligned block; up is positive Y.</summary>
public enum ModelFace { Up, Down, North, South, East, West }

/// <summary>A face's material slot and normalized UV rectangle.</summary>
public sealed record ModelFaceDefinition(string MaterialSlot, float U0, float V0, float U1, float V1);

/// <summary>A model draft; unspecified geometry and faces inherit from the parent.</summary>
public sealed class ModelDefinition
{
    public ResourceId Id { get; }
    public ResourceId? Parent { get; }
    public string? Geometry { get; }
    public IReadOnlyDictionary<ModelFace, ModelFaceDefinition> Faces { get; }

    public ModelDefinition(ResourceId id, ResourceId? parent, string? geometry,
        IReadOnlyDictionary<ModelFace, ModelFaceDefinition> faces)
    {
        if (!id.IsValid) throw new ArgumentException("Model ID must be valid.", nameof(id));
        if (parent is { IsValid: false }) throw new ArgumentException("Parent ID must be valid.", nameof(parent));
        ArgumentNullException.ThrowIfNull(faces);
        if (faces.Any(f => f.Value is null || string.IsNullOrWhiteSpace(f.Value.MaterialSlot)))
            throw new ArgumentException("Each face must have a material slot.", nameof(faces));
        Id = id;
        Parent = parent;
        Geometry = geometry;
        Faces = faces.ToFrozenDictionary();
    }
}

/// <summary>Validated model data with inherited values already resolved.</summary>
public sealed class ResolvedModel
{
    public ResourceId Id { get; }
    public string Geometry { get; }
    public IReadOnlyDictionary<ModelFace, ModelFaceDefinition> Faces { get; }

    public ResolvedModel(ResourceId id, string geometry, IReadOnlyDictionary<ModelFace, ModelFaceDefinition> faces)
    {
        Id = id;
        Geometry = geometry;
        Faces = faces.ToFrozenDictionary();
    }
}
