using TKingEngine.Internal.Shader.Reflection.Types;

namespace TKingEngine.Internal.Shader.Reflection.Resources;

/// <summary>Layout metadata of a reflected shader resource.</summary>
public sealed record ShaderResourceLayout(
    int?                          Size = null,
    int?                          Alignment = null,
    int?                          Offset = null,
    int?                          ArrayStride = null,
    int?                          MatrixStride = null,
    bool?                         RowMajor = null,
    ShaderInformationAvailability Availability = ShaderInformationAvailability.Known
    );