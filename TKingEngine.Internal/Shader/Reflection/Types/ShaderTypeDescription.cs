using System.Collections.ObjectModel;

namespace TKingEngine.Internal.Shader.Reflection.Types;

/// <summary>Structural description of a reflected shader type.</summary>
public sealed class ShaderTypeDescription
{
    public ShaderTypeKind Kind { get; }
    public ShaderScalarType Scalar { get; }
    public int VectorWidth { get; }
    public int MatrixColumns { get; }
    public int MatrixRows { get; }
    public int? ArrayLength { get; }
    public ShaderInformationAvailability Availability { get; }
    public IReadOnlyList<ShaderTypeMember> Members { get; }

    public ShaderTypeDescription(
        ShaderTypeKind                 kind,
        ShaderScalarType               scalar = ShaderScalarType.Unknown,
        int                            vectorWidth = 0,
        int                            matrixColumns = 0,
        int                            matrixRows = 0,
        int?                           arrayLength = null,
        ShaderInformationAvailability  availability = ShaderInformationAvailability.Known,
        IEnumerable<ShaderTypeMember>? members = null
        )
    {
        Kind          = kind;
        Scalar        = scalar;
        VectorWidth   = vectorWidth;
        MatrixColumns = matrixColumns;
        MatrixRows    = matrixRows;
        ArrayLength   = arrayLength;
        Availability  = availability;
        Members       = new ReadOnlyCollection<ShaderTypeMember>(
            (members ?? Enumerable.Empty<ShaderTypeMember>()).ToArray()
            );
    }
}