using System.Collections.ObjectModel;

using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Domain;

public readonly record struct ShaderProgramVariantAssignment(
    ShaderStage      Stage,
    ShaderVariantId  Variant,
    ShaderArtifactId Artifact
    )
{
    public bool IsValid => Enum.IsDefined(Stage) && Variant.IsValid && Artifact.IsValid;
}

/// <summary>
///     Engine-internal definition of a shader program variant over per-stage assignments.
/// </summary>
/// <remarks>
///     Input of the variant composition phase. Unlike the public API variant definition,
///     which carries program identity and define configuration, this definition carries
///     the resolved stage-to-variant and stage-to-artifact assignments.
/// </remarks>
public sealed class ShaderProgramVariantArtifactDefinition
{

    public ShaderProgramVariantDomainId Id { get; }
    public ShaderProgramDomainId Program { get; }
    public string? Label { get; }
    public IReadOnlyList<ShaderProgramVariantAssignment> Assignments { get; }
    public ShaderProgramVariantArtifactDefinition(
        ShaderProgramVariantDomainId                id,
        ShaderProgramDomainId                       program,
        IEnumerable<ShaderProgramVariantAssignment> assignments,
        string?                                     label = null
        )
    {
        if (!id.IsValid)
            throw new ArgumentException(
                "The program-variant identity is invalid.",
                nameof(id)
                );

        if (!program.IsValid)
            throw new ArgumentException(
                "The program identity is invalid.",
                nameof(program)
                );

        ArgumentNullException.ThrowIfNull(assignments);

        Id          = id;
        Program     = program;
        Label       = string.IsNullOrWhiteSpace(label) ? null : label;
        Assignments = new ReadOnlyCollection<ShaderProgramVariantAssignment>(assignments.ToArray());
    }
}

public sealed class ShaderProgramVariant
{

    public ShaderProgramVariantDomainId Id { get; }
    public ShaderProgramDomainId Program { get; }
    public string CompositionFingerprint { get; }
    public string? Label { get; }
    public IReadOnlyList<ShaderProgramVariantAssignment> Assignments { get; }
    public ShaderProgramVariant(
        ShaderProgramVariantDomainId                id,
        ShaderProgramDomainId                       program,
        string                                      compositionFingerprint,
        IEnumerable<ShaderProgramVariantAssignment> assignments,
        string?                                     label = null
        )
    {
        if (!id.IsValid)
            throw new ArgumentException(
                "The program-variant identity is invalid.",
                nameof(id)
                );

        if (!program.IsValid)
            throw new ArgumentException(
                "The program identity is invalid.",
                nameof(program)
                );

        ArgumentException.ThrowIfNullOrWhiteSpace(compositionFingerprint);
        ArgumentNullException.ThrowIfNull(assignments);

        Id                     = id;
        Program                = program;
        CompositionFingerprint = compositionFingerprint;
        Label                  = string.IsNullOrWhiteSpace(label) ? null : label;
        Assignments            = new ReadOnlyCollection<ShaderProgramVariantAssignment>(assignments.ToArray());
    }
}
