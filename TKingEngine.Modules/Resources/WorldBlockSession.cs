using TKingEngine.API.Module.Block;
using TKingEngine.API.Resources;
using TKingEngine.Modules.Resources.Registry;

namespace TKingEngine.Modules.Resources;

/// <summary>Owns the runtime handles assigned to missing resources within one world.</summary>
internal sealed class WorldBlockSession
{
    private readonly BlockRegistry _blocks;
    private readonly Dictionary<ResourceId, BlockRuntimeId> _missing = new();
    private readonly Dictionary<BlockRuntimeId, ResourceId> _missingById = new();
    private readonly object _lock = new();
    private int _next;

    public WorldBlockSession(BlockRegistry blocks)
    {
        if (!blocks.IsFrozen) throw new InvalidOperationException("Content must be finalized before loading world data.");
        _blocks = blocks;
        _next = blocks.Count;
    }

    internal BlockRuntimeId Resolve(ResourceId id, out bool missing)
    {
        if (_blocks.TryGetRuntimeId(id, out var runtimeId)) { missing = false; return runtimeId; }
        missing = true;
        lock (_lock)
        {
            if (_missing.TryGetValue(id, out runtimeId)) return runtimeId;
            if (_next > ushort.MaxValue) throw new InvalidOperationException("Runtime block ID capacity exceeded while preserving missing resources.");
            runtimeId = new BlockRuntimeId((ushort)_next++);
            _missing.Add(id, runtimeId);
            _missingById.Add(runtimeId, id);
            return runtimeId;
        }
    }

    public bool TryGetMissing(BlockRuntimeId id, out ResourceId resourceId)
    {
        lock (_lock) return _missingById.TryGetValue(id, out resourceId);
    }

    public WorldChunkSnapshot CreateChunk(IReadOnlyList<WorldPaletteEntry> palette, IReadOnlyList<ushort> cells)
        => new WorldChunkSnapshot(this, palette, cells);

    public WorldChunkSnapshot LoadChunk(string json) => WorldChunkSnapshot.Load(this, json);
}
