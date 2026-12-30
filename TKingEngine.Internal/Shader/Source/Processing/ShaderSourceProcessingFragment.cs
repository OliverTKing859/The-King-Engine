using TKingEngine.Internal.Shader.Source.References;

namespace TKingEngine.Internal.Shader.Source.Processing;

/// <summary>Processed content of a shader source unit with its reference occurrences.</summary>
public sealed record ShaderSourceProcessingFragment(
    string                                         Content,
    IReadOnlyList<ShaderSourceReferenceOccurrence> References
    );