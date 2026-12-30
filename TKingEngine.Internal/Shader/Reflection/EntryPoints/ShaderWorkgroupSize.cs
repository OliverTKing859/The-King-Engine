using TKingEngine.Internal.Shader.Reflection.Types;

namespace TKingEngine.Internal.Shader.Reflection.EntryPoints;

/// <summary>Workgroup size of a reflected shader entry point.</summary>
public sealed record ShaderWorkgroupSize(
    int?                          X,
    int?                          Y,
    int?                          Z,
    ShaderInformationAvailability Availability,
    IReadOnlyList<int>?           SpecializationConstantIds = null
    );