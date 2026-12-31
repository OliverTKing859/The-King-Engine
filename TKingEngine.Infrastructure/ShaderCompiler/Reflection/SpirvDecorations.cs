namespace TKingEngine.Infrastructure.ShaderCompiler.Reflection;

/// <summary>
///     Decoded SPIR-V decoration state for a single module-level entry.
/// </summary>
internal sealed class SpirvDecorations
{
    public int? SpecId { get; set; }
    public int? Location { get; set; }
    public int? Component { get; set; }
    public int? Binding { get; set; }
    public int? DescriptorSet { get; set; }
    public int? ArrayStride { get; set; }
    public int? MatrixStride { get; set; }
    public bool? RowMajor { get; set; }
    public string? BuiltIn { get; set; }
    public List<string> Qualifiers { get; } = new();
}