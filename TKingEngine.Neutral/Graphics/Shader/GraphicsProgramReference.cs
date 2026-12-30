using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Neutral.Graphics.Shader;

/// <summary>
///     Backend-neutral identity of a composed shader program: the program domain identity
///     together with the fingerprint of the composition it was built from.
/// </summary>
public readonly record struct GraphicsProgramReference(
    ShaderProgramDomainId Program,
    string                CompositionFingerprint
    )
{
    public bool IsValid => Program.IsValid && !string.IsNullOrWhiteSpace(CompositionFingerprint);
}
