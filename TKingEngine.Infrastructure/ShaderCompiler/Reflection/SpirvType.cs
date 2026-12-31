namespace TKingEngine.Infrastructure.ShaderCompiler.Reflection;

/// <summary>
///     Domain representation of a decoded SPIR-V type.
/// </summary>
internal sealed class SpirvType
{
    public SpirvTypeKind Kind { get; }
    public uint ElementType { get; }
    public uint LengthId { get; }
    public int ElementCount { get; }
    public int RowCount { get; }
    public bool Signed { get; }
    public IReadOnlyList<uint> Members { get; }

    public SpirvType(
        SpirvTypeKind        kind,
        uint                 elementType = 0,
        uint                 lengthId = 0,
        int                  elementCount = 0,
        int                  rowCount = 0,
        bool                 signed = false,
        IReadOnlyList<uint>? members = null
        )
    {
        Kind         = kind;
        ElementType  = elementType;
        LengthId     = lengthId;
        ElementCount = elementCount;
        RowCount     = rowCount;
        Signed       = signed;
        Members      = members ?? System.Array.Empty<uint>();
    }

    public static SpirvType Int(bool signed) => new(SpirvTypeKind.Int, signed: signed);

    public static SpirvType Vector(uint element, uint count) => new(
        SpirvTypeKind.Vector,
        element,
        elementCount: checked((int)count)
        );

    public static SpirvType Matrix(uint column, uint count) => new(
        SpirvTypeKind.Matrix,
        column,
        elementCount: checked((int)count)
        );

    public static SpirvType Array(uint element, uint length) => new(SpirvTypeKind.Array, element, lengthId: length);

    public static SpirvType Structure(IReadOnlyList<uint> members) => new(SpirvTypeKind.Structure, members: members);
}