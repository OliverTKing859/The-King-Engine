using TKingEngine.API.Module.Block;

namespace TKingEngine.API.Resources;

/// <summary>A persistent palette entry and optional, opaque JSON state payload.</summary>
public sealed record WorldPaletteEntry(ResourceId Id, string? StateJson = null);

/// <summary>Allocates missing-resource handles consistently across all chunks in one world.</summary>
public interface IWorldBlockSession
{
    IWorldChunkSnapshot CreateChunk(IReadOnlyList<WorldPaletteEntry> palette, IReadOnlyList<ushort> cells);
    IWorldChunkSnapshot LoadChunk(string json);
    bool TryGetMissing(BlockRuntimeId id, out ResourceId resourceId);
}

/// <summary>A saved chunk whose cell indices retain their persistent palette identity.</summary>
public interface IWorldChunkSnapshot
{
    IReadOnlyList<WorldPaletteEntry> Palette { get; }
    int CellCount { get; }
    ushort GetPaletteIndex(int cell);
    BlockRuntimeId GetRuntimeId(int cell);
    bool IsMissing(int paletteIndex);
    string Serialize();
}
