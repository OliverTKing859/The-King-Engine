using System.Text.Json;
using TKingEngine.API.Module.Block;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Model;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Resources;
using TKingEngine.Composition.Modules.Contracts.Assets;
using TKingEngine.Modules.Resources.Model;
using TKingEngine.Modules.Resources.Registry;

namespace TKingEngine.Modules.Resources;

/// <summary>Loads typed definitions and validates their dependencies before publishing runtime IDs.</summary>
internal sealed class ContentRegistry : IContentRegistry
{
    private readonly BlockRegistry _blocks = new();
    private readonly ResourceRegistry<MaterialDefinition> _materials = new();
    private readonly ResourceRegistry<ModelDefinition> _models = new();
    private readonly ResourceRegistry<TextureDefinition> _textures = new();
    private readonly Dictionary<Type, object> _customResources = new();
    private bool _isFinalized;
    private Dictionary<ResourceId, ResolvedModel>? _resolved;
    public IReadOnlyBlockRegistry Blocks => _blocks;
    public IReadOnlyResourceRegistry<MaterialDefinition> Materials => _materials;
    public IReadOnlyResourceRegistry<ModelDefinition> Models => _models;
    public IReadOnlyResourceRegistry<TextureDefinition> Textures => _textures;

    public RegistrationResult RegisterCustom<T>(ResourceId id, T definition, ResourceProvenance provenance) where T : class
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(provenance);
        if (_isFinalized) return RegistrationResult.Failure("registry.frozen", "Content is already finalized.");
        return GetOrCreateCustomRegistry<T>().Register(id, definition, provenance);
    }

    public IReadOnlyResourceRegistry<T> GetCustomResources<T>() where T : class
    {
        if (_customResources.TryGetValue(typeof(T), out object? registry))
            return (IReadOnlyResourceRegistry<T>)registry;
        throw new InvalidOperationException($"No custom content of type '{typeof(T).FullName}' has been registered.");
    }

    public RegistrationResult RegisterTextureJson(string json, ResourceProvenance provenance) => Parse(json, provenance, root =>
    {
        ResourceId id = Id(root, "id");
        string path = RequiredString(root, "asset");
        if (!path.Contains("://", StringComparison.Ordinal)) throw new FormatException("A texture asset requires an explicit mount path.");
        AssetPathParser.Parse(path);
        return _textures.Register(id, new TextureDefinition(id, path), provenance);
    });

    public RegistrationResult RegisterBlockJson(string json, ResourceProvenance provenance) => Parse(json, provenance, root =>
    {
        ResourceId id = Id(root, "id");
        JsonElement props = root.GetProperty("properties");
        var slots = ReadIds(root, "materials");
        ResourceId? model = root.TryGetProperty("model", out var m) ? ResourceId.Parse(m.GetString()!) : null;
        var block = new BlockDefinition(id, props.GetProperty("solid").GetBoolean(), props.GetProperty("opaque").GetBoolean(),
            props.GetProperty("replaceable").GetBoolean(), RequiredString(props, "render"), RequiredString(props, "collision"),
            RequiredString(props, "occlusion"), model, slots);
        if (block.RenderType is not ("model" or "none") || block.Collision is not ("full" or "none") || block.Occlusion is not ("full" or "none"))
            throw new FormatException("Unsupported block render, collision, or occlusion value.");
        if ((block.RenderType == "model") != block.Model.HasValue)
            throw new FormatException("Model-rendered blocks require a model; invisible blocks must not have one.");
        return _blocks.Register(block, provenance);
    });

    public RegistrationResult RegisterMaterialJson(string json, ResourceProvenance provenance) => Parse(json, provenance, root =>
    {
        ResourceId id = Id(root, "id");
        var material = new MaterialDefinition(id, RequiredString(root, "renderLayer"), ReadIds(root, "textures"));
        if (material.RenderLayer != "opaque" || !material.Textures.ContainsKey("albedo"))
            throw new FormatException("Initial materials require the opaque render layer and an albedo texture.");
        return _materials.Register(id, material, provenance);
    });

    public RegistrationResult RegisterModelJson(string json, ResourceProvenance provenance) => Parse(json, provenance, root =>
    {
        ResourceId id = Id(root, "id");
        ResourceId? parent = root.TryGetProperty("parent", out var p) ? ResourceId.Parse(p.GetString()!) : null;
        string? geometry = root.TryGetProperty("geometry", out var g) ? g.GetString() : null;
        var faces = new Dictionary<ModelFace, ModelFaceDefinition>();
        if (root.TryGetProperty("faces", out var faceObject))
        {
            foreach (var face in faceObject.EnumerateObject())
            {
                if (!Enum.TryParse(face.Name, true, out ModelFace direction) || !Enum.IsDefined(direction))
                    throw new FormatException($"Unknown face '{face.Name}'.");
                string slot = RequiredString(face.Value, "materialSlot");
                float[] uv = face.Value.GetProperty("uv").EnumerateArray().Select(x => x.GetSingle()).ToArray();
                if (uv.Length != 4 || uv.Any(x => !float.IsFinite(x))) throw new FormatException("A face UV must contain four finite values.");
                if (!faces.TryAdd(direction, new(slot, uv[0], uv[1], uv[2], uv[3])))
                    throw new FormatException($"Duplicate face '{face.Name}'.");
            }
        }
        return _models.Register(id, new ModelDefinition(id, parent, geometry, faces), provenance);
    });

    public RegistrationResult Finalize(ResourceId airId)
    {
        if (_blocks.IsFrozen) return RegistrationResult.Failure("registry.frozen", "Content is already finalized.");
        var resolver = new ModelResolver(_models);
        var models = new Dictionary<ResourceId, ResolvedModel>();
        foreach (var entry in _models.Entries)
        {
            if (!resolver.TryResolve(entry.Key, out var model, out var diagnostic)) return new(false, diagnostic);
            models.Add(entry.Key, model);
        }
        foreach (var entry in _blocks.Entries)
        {
            BlockDefinition block = entry.Value.Definition;
            if (block.Model is not ResourceId modelId) continue;
            if (!models.TryGetValue(modelId, out var model))
                return RegistrationResult.Failure("block.model_missing", $"Block '{block.Id}' refers to missing model '{modelId}'.");
            foreach (var face in model.Faces.Values)
            {
                if (!block.Materials.TryGetValue(face.MaterialSlot, out var materialId))
                    return RegistrationResult.Failure("block.slot_missing", $"Block '{block.Id}' has no material slot '{face.MaterialSlot}'.");
                if (!_materials.TryGet(materialId, out _))
                    return RegistrationResult.Failure("block.material_missing", $"Block '{block.Id}' refers to missing material '{materialId}'.");
            }
        }
        RegistrationResult result = _blocks.Finalize(airId);
        if (!result.Succeeded) return result;
        _materials.Freeze();
        _models.Freeze();
        _textures.Freeze();
        foreach (object registry in _customResources.Values)
            ((IFreezableResourceRegistry)registry).Freeze();
        _resolved = models;
        _isFinalized = true;
        return RegistrationResult.Success;
    }

    public bool TryGetResolvedModel(ResourceId id, out ResolvedModel model)
    {
        model = null!;
        return _resolved is not null && _resolved.TryGetValue(id, out model!);
    }

    public IWorldBlockSession CreateWorldBlockSession() => new WorldBlockSession(_blocks);

    private static RegistrationResult Parse(string json, ResourceProvenance provenance, Func<JsonElement, RegistrationResult> parse)
    {
        ArgumentNullException.ThrowIfNull(provenance);
        try
        {
            using JsonDocument doc = JsonDocument.Parse(json);
            if (doc.RootElement.GetProperty("schemaVersion").GetInt32() != 1)
                throw new FormatException("Unsupported schema version.");
            return parse(doc.RootElement);
        }
        catch (Exception e) when (e is JsonException or FormatException or InvalidOperationException or KeyNotFoundException or ArgumentException)
        {
            return RegistrationResult.Failure("content.invalid", $"'{provenance.Source}': {e.Message}");
        }
    }

    private ResourceRegistry<T> GetOrCreateCustomRegistry<T>() where T : class
    {
        if (_customResources.TryGetValue(typeof(T), out object? registry))
            return (ResourceRegistry<T>)registry;
        ResourceRegistry<T> created = new();
        _customResources.Add(typeof(T), created);
        return created;
    }

    private static string RequiredString(JsonElement root, string name)
    {
        string? value = root.GetProperty(name).GetString();
        return !string.IsNullOrWhiteSpace(value) ? value : throw new FormatException($"'{name}' must be a non-empty string.");
    }
    private static ResourceId Id(JsonElement root, string name) => ResourceId.Parse(RequiredString(root, name));
    private static Dictionary<string, ResourceId> ReadIds(JsonElement root, string name)
    {
        var values = new Dictionary<string, ResourceId>(StringComparer.Ordinal);
        if (root.TryGetProperty(name, out var obj))
            foreach (var property in obj.EnumerateObject()) values.Add(property.Name, ResourceId.Parse(property.Value.GetString()!));
        return values;
    }
}
