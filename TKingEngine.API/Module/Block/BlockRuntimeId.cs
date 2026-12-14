namespace TKingEngine.API.Module.Block;

/// <summary>A process-local block handle. This value is not a persistent identity.</summary>
public readonly record struct BlockRuntimeId(ushort Value)
{
    public static BlockRuntimeId Air => new(0);
}
