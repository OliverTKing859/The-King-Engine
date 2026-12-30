using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Neutral.Graphics.Shader;

/// <summary>
/// Backend-neutral description of a GPU-facing shader module reference.
/// </summary>
/// <remarks>
/// The stage and entry point are immutable snapshots supplied by the Shader Module from the
/// referenced artifact. They are not an alternate source of shader truth and are never compiled here.
/// </remarks>
public sealed class GraphicsShaderModuleDescription
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderArtifactId     Artifact   { get; }
    public ShaderArtifactFormat Format     { get; }
    public ShaderStage          Stage      { get; }
    public string               EntryPoint { get; }

    // ════════════════════════════════════════════════════════════════════════════════
    // SHADER MODULE DESCRIPTION
    // ════════════════════════════════════════════════════════════════════════════════
    public GraphicsShaderModuleDescription(
        ShaderArtifactId     artifact,
        ShaderArtifactFormat format,
        ShaderStage          stage,
        string               entryPoint
        )
    {
        if (!artifact.IsValid)
            throw new ArgumentException("The shader artifact identity is invalid.", nameof(artifact)
            );

        if (!format.IsValid)
            throw new ArgumentException("The shader artifact format is invalid.", nameof(format)
            );

        if (!Enum.IsDefined(stage))
            throw new ArgumentOutOfRangeException(nameof(stage)
            );

        ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint);

        Artifact   = artifact;
        Format     = format;
        Stage      = stage;
        EntryPoint = entryPoint;
    }
}

// ════════════════════════════════════════════════════════════════════════════════
// PROGRAMM REFERENCE
// ════════════════════════════════════════════════════════════════════════════════
public readonly record struct GraphicsProgramReference(
    ShaderProgramDomainId Program,
    string                CompositionFingerprint
    )
{
    public bool IsValid => Program.IsValid && !string.IsNullOrWhiteSpace(CompositionFingerprint);
}
