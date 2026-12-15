using TKingEngine.API.Module.Model;
using TKingEngine.API.Resources;
using TKingEngine.Modules.Resources.Registry;

namespace TKingEngine.Modules.Resources.Model;

/// <summary>Resolves model inheritance before any render data is built.</summary>
internal sealed class ModelResolver
{
    private readonly ResourceRegistry<ModelDefinition> _models;
    private readonly Dictionary<ResourceId, ResolvedModel> _resolved = new();
    private readonly HashSet<ResourceId> _visiting = new();

    public ModelResolver(ResourceRegistry<ModelDefinition> models) => _models = models;

    public bool TryResolve(ResourceId id, out ResolvedModel model, out RegistryDiagnostic? diagnostic)
    {
        if (_resolved.TryGetValue(id, out model!)) { diagnostic = null; return true; }
        if (!_models.TryGet(id, out ModelDefinition definition))
        {
            diagnostic = new("model.missing", $"Model '{id}' is not registered.");
            model = null!;
            return false;
        }
        if (!_visiting.Add(id))
        {
            diagnostic = new("model.cycle", $"Model inheritance cycle reaches '{id}'.");
            model = null!;
            return false;
        }
        try
        {
            string? geometry = definition.Geometry;
            var faces = new Dictionary<ModelFace, ModelFaceDefinition>();
            if (definition.Parent is ResourceId parentId)
            {
                if (!TryResolve(parentId, out var parent, out diagnostic))
                {
                    diagnostic = new(diagnostic!.Code, $"Model '{id}': {diagnostic.Message}");
                    model = null!;
                    return false;
                }
                geometry ??= parent.Geometry;
                foreach (var face in parent.Faces) faces.Add(face.Key, face.Value);
            }
            foreach (var face in definition.Faces) faces[face.Key] = face.Value;
            if (geometry != "cube" || Enum.GetValues<ModelFace>().Any(face => !faces.ContainsKey(face)))
            {
                diagnostic = new("model.invalid", $"Model '{id}' must resolve cube geometry and all six faces.");
                model = null!;
                return false;
            }
            model = new ResolvedModel(id, geometry, faces);
            _resolved.Add(id, model);
            diagnostic = null;
            return true;
        }
        finally { _visiting.Remove(id); }
    }
}
