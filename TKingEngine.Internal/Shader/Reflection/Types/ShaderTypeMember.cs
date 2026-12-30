namespace TKingEngine.Internal.Shader.Reflection.Types;

/// <summary>A single member of a reflected shader structure type.</summary>
public sealed record ShaderTypeMember(
    string                        Name,
    ShaderTypeDescription         Type,
    int?                          Offset = null,
    int?                          Size = null,
    int?                          Alignment = null,
    int?                          ArrayStride = null,
    int?                          MatrixStride = null,
    bool?                         RowMajor = null,
    ShaderInformationAvailability Availability = ShaderInformationAvailability.Known
    );