using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using TKingEngine.API.Module.Block;
using TKingEngine.API.Resources;

namespace TKingEngine.Modules.Resources;

/// <summary>Preserves palette indices and raw state separately from ephemeral runtime handles.</summary>
internal sealed class WorldChunkSnapshot : IWorldChunkSnapshot
{
    private readonly ushort[] _cells;
    private readonly BlockRuntimeId[] _runtimeIds;
    private readonly bool[] _missing;
    public IReadOnlyList<WorldPaletteEntry> Palette { get; }
    public int CellCount => _cells.Length;

    public WorldChunkSnapshot(WorldBlockSession session, IReadOnlyList<WorldPaletteEntry> palette, IReadOnlyList<ushort> cells)
    {
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentNullException.ThrowIfNull(cells);
        if (palette.Count is < 1 or > ushort.MaxValue + 1) throw new ArgumentException("Invalid palette size.", nameof(palette));
        var entries = new WorldPaletteEntry[palette.Count];
        _runtimeIds = new BlockRuntimeId[palette.Count];
        _missing = new bool[palette.Count];
        _cells = cells.ToArray();
        if (_cells.Any(index => index >= entries.Length)) throw new ArgumentException("A cell references an invalid palette index.", nameof(cells));
        for (int i = 0; i < palette.Count; i++)
        {
            WorldPaletteEntry entry = palette[i] ?? throw new ArgumentException("Palette entry cannot be null.", nameof(palette));
            if (!entry.Id.IsValid) throw new ArgumentException("Palette resource ID must be valid.", nameof(palette));
            if (entry.StateJson is not null) using (JsonDocument.Parse(entry.StateJson)) { }
            entries[i] = entry;
        }
        for (int i = 0; i < entries.Length; i++)
            _runtimeIds[i] = session.Resolve(entries[i].Id, out _missing[i]);
        Palette = new ReadOnlyCollection<WorldPaletteEntry>(entries);
    }

    public ushort GetPaletteIndex(int cell) => _cells[cell];
    public BlockRuntimeId GetRuntimeId(int cell) => _runtimeIds[_cells[cell]];
    public bool IsMissing(int paletteIndex) => _missing[paletteIndex];

    public string Serialize()
    {
        var entries = Palette.Select(entry => new EntryDto { Id = entry.Id.ToString(), State = ParseState(entry.StateJson) }).ToArray();
        return JsonSerializer.Serialize(new DocumentDto { SchemaVersion = 1, Palette = entries, Cells = _cells }, JsonOptions);
    }

    public static WorldChunkSnapshot Load(WorldBlockSession session, string json)
    {
        DocumentDto data = JsonSerializer.Deserialize<DocumentDto>(json, JsonOptions)
            ?? throw new FormatException("World chunk document is empty.");
        if (data.SchemaVersion != 1 || data.Palette is null || data.Cells is null)
            throw new FormatException("Invalid or unsupported world chunk document.");
        WorldPaletteEntry[] entries = data.Palette.Select(entry => entry is null || entry.Id is null
            ? throw new FormatException("World palette entry is missing its ID.")
            : new WorldPaletteEntry(ResourceId.Parse(entry.Id), entry.State?.GetRawText())).ToArray();
        return new WorldChunkSnapshot(session, entries, data.Cells);
    }

    private static JsonElement? ParseState(string? json)
    {
        if (json is null) return null;
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
    private sealed class EntryDto { public string? Id { get; set; } public JsonElement? State { get; set; } }
    private sealed class DocumentDto { public int SchemaVersion { get; set; } public EntryDto[]? Palette { get; set; } public ushort[]? Cells { get; set; } }
}
