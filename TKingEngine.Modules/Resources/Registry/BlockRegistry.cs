using TKingEngine.API.Module.Block;
using TKingEngine.API.Resources;

namespace TKingEngine.Modules.Resources.Registry;

internal sealed class BlockRegistry : IBlockRegistry
{
    private readonly ResourceRegistry<BlockDefinition> _definitions = new();
    private readonly int _capacity;
    private Dictionary<ResourceId, BlockRuntimeId>? _ids;
    private BlockDefinition[]? _byId;
    public BlockRegistry(int capacity = ushort.MaxValue + 1)
    {
        if (capacity is < 1 or > ushort.MaxValue + 1) throw new ArgumentOutOfRangeException(nameof(capacity));
        _capacity = capacity;
    }

    public int Count => _definitions.Count;
    internal IEnumerable<KeyValuePair<ResourceId, (BlockDefinition Definition, ResourceProvenance Provenance)>> Entries => _definitions.Entries;
    public bool IsFrozen => _definitions.IsFrozen;
    public RegistrationResult Register(BlockDefinition definition, ResourceProvenance provenance)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return _definitions.Register(definition.Id, definition, provenance);
    }
    public bool TryGet(ResourceId id, out BlockDefinition definition) => _definitions.TryGet(id, out definition);
    public bool TryGetProvenance(ResourceId id, out ResourceProvenance provenance) => _definitions.TryGetProvenance(id, out provenance);

    public RegistrationResult Finalize(ResourceId airId)
    {
        if (IsFrozen) return RegistrationResult.Failure("registry.frozen", "The block registry is already frozen.");
        if (!_definitions.TryGet(airId, out BlockDefinition air))
            return RegistrationResult.Failure("block.air_missing", $"Air block '{airId}' is not registered.");
        if (air.RenderType != "none" || air.Solid || air.Opaque || air.Occlusion != "none" || air.Collision != "none" || !air.Replaceable)
            return RegistrationResult.Failure("block.air_invalid", $"Air block '{airId}' must be invisible, non-solid, non-occluding, non-colliding, and replaceable.");
        if (Count > _capacity)
            return RegistrationResult.Failure("block.capacity", $"{Count} blocks exceed the runtime capacity of {_capacity}.");

        var byId = new BlockDefinition[Count];
        var ids = new Dictionary<ResourceId, BlockRuntimeId>(Count);
        byId[0] = air;
        ids.Add(airId, BlockRuntimeId.Air);
        int next = 1;
        foreach (var entry in _definitions.Entries.Where(e => e.Key != airId).OrderBy(e => e.Key.ToString(), StringComparer.Ordinal))
        {
            ids.Add(entry.Key, new BlockRuntimeId(checked((ushort)next)));
            byId[next++] = entry.Value.Definition;
        }
        _ids = ids;
        _byId = byId;
        _definitions.Freeze();
        return RegistrationResult.Success;
    }

    public bool TryGetRuntimeId(ResourceId id, out BlockRuntimeId runtimeId)
    {
        runtimeId = default;
        return _ids is not null && _ids.TryGetValue(id, out runtimeId);
    }

    public bool TryGet(BlockRuntimeId runtimeId, out BlockDefinition definition)
    {
        if (_byId is not null && runtimeId.Value < _byId.Length)
        {
            definition = _byId[runtimeId.Value];
            return true;
        }
        definition = null!;
        return false;
    }
}
