using TKingEngine.API.Module.Block;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Model;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Resources;
using TKingEngine.Modules.Resources;
using TKingEngine.Modules.Resources.Registry;

namespace TKingEngine.Modules.Assets.Facade;

/// <summary>Projects one content-registration session through the public resource contracts.</summary>
internal sealed class ContentRegistryFacade : IContentRegistry
{
    private readonly ContentRegistry _registry;
    private readonly IReadOnlyBlockRegistry _blocks;
    private readonly IReadOnlyResourceRegistry<MaterialDefinition> _materials;
    private readonly IReadOnlyResourceRegistry<ModelDefinition> _models;
    private readonly IReadOnlyResourceRegistry<TextureDefinition> _textures;

    public ContentRegistryFacade(ContentRegistry registry)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _blocks = new BlockRegistryFacade(registry.Blocks);
        _materials = new ResourceRegistryFacade<MaterialDefinition>(registry.Materials);
        _models = new ResourceRegistryFacade<ModelDefinition>(registry.Models);
        _textures = new ResourceRegistryFacade<TextureDefinition>(registry.Textures);
    }

    public IReadOnlyBlockRegistry Blocks => _blocks;
    public IReadOnlyResourceRegistry<MaterialDefinition> Materials => _materials;
    public IReadOnlyResourceRegistry<ModelDefinition> Models => _models;
    public IReadOnlyResourceRegistry<TextureDefinition> Textures => _textures;

    public RegistrationResult RegisterBlockJson(string json, ResourceProvenance provenance)
        => _registry.RegisterBlockJson(json, provenance);

    public RegistrationResult RegisterMaterialJson(string json, ResourceProvenance provenance)
        => _registry.RegisterMaterialJson(json, provenance);

    public RegistrationResult RegisterModelJson(string json, ResourceProvenance provenance)
        => _registry.RegisterModelJson(json, provenance);

    public RegistrationResult RegisterTextureJson(string json, ResourceProvenance provenance)
        => _registry.RegisterTextureJson(json, provenance);

    public RegistrationResult RegisterCustom<T>(ResourceId id, T definition, ResourceProvenance provenance)
        where T : class
        => _registry.RegisterCustom(id, definition, provenance);

    public IReadOnlyResourceRegistry<T> GetCustomResources<T>() where T : class
        => new ResourceRegistryFacade<T>(_registry.GetCustomResources<T>());

    public RegistrationResult Finalize(ResourceId airId) => _registry.Finalize(airId);

    public bool TryGetResolvedModel(ResourceId id, out ResolvedModel model)
        => _registry.TryGetResolvedModel(id, out model);

    public IWorldBlockSession CreateWorldBlockSession()
        => new WorldBlockSessionFacade(_registry.CreateWorldBlockSession());

    private sealed class BlockRegistryFacade(BlockRegistry registry) : IReadOnlyBlockRegistry
    {
        public bool TryGet(ResourceId id, out BlockDefinition definition)
            => registry.TryGet(id, out definition);

        public bool TryGetProvenance(ResourceId id, out ResourceProvenance provenance)
            => registry.TryGetProvenance(id, out provenance);

        public int Count => registry.Count;
        public bool IsFrozen => registry.IsFrozen;

        public bool TryGetRuntimeId(ResourceId id, out BlockRuntimeId runtimeId)
            => registry.TryGetRuntimeId(id, out runtimeId);

        public bool TryGet(BlockRuntimeId runtimeId, out BlockDefinition definition)
            => registry.TryGet(runtimeId, out definition);
    }

    private sealed class ResourceRegistryFacade<T>(ResourceRegistry<T> registry) : IReadOnlyResourceRegistry<T>
        where T : class
    {
        public bool TryGet(ResourceId id, out T definition) => registry.TryGet(id, out definition);
        public bool TryGetProvenance(ResourceId id, out ResourceProvenance provenance)
            => registry.TryGetProvenance(id, out provenance);
        public IReadOnlyList<ResourceDefinitionEntry<T>> GetEntries() => registry.GetEntries();
        public int Count => registry.Count;
        public bool IsFrozen => registry.IsFrozen;
    }

    private sealed class WorldBlockSessionFacade(WorldBlockSession session) : IWorldBlockSession
    {
        public IWorldChunkSnapshot CreateChunk(
            IReadOnlyList<WorldPaletteEntry> palette,
            IReadOnlyList<ushort> cells)
            => new WorldChunkSnapshotFacade(session.CreateChunk(palette, cells));

        public IWorldChunkSnapshot LoadChunk(string json)
            => new WorldChunkSnapshotFacade(session.LoadChunk(json));

        public bool TryGetMissing(BlockRuntimeId id, out ResourceId resourceId)
            => session.TryGetMissing(id, out resourceId);
    }

    private sealed class WorldChunkSnapshotFacade(WorldChunkSnapshot snapshot) : IWorldChunkSnapshot
    {
        public IReadOnlyList<WorldPaletteEntry> Palette => snapshot.Palette;
        public int CellCount => snapshot.CellCount;
        public ushort GetPaletteIndex(int cell) => snapshot.GetPaletteIndex(cell);
        public BlockRuntimeId GetRuntimeId(int cell) => snapshot.GetRuntimeId(cell);
        public bool IsMissing(int paletteIndex) => snapshot.IsMissing(paletteIndex);
        public string Serialize() => snapshot.Serialize();
    }
}
