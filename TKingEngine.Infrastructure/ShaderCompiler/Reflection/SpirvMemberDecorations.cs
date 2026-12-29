namespace TKingEngine.Infrastructure.ShaderCompiler.Reflection;

/// <summary>
///     Decoded SPIR-V member decoration state for a single struct member.
/// </summary>
internal sealed class SpirvMemberDecorations
{
    public int? Offset { get; set; }
    public int? MatrixStride { get; set; }
    public bool? RowMajor { get; set; }
}