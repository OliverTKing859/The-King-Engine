using System.Collections.ObjectModel;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Domain;

public readonly record struct ShaderProgramVariantAssignment(
    ShaderStage Stage,
    ShaderVariantId Variant,
    ShaderArtifactId Artifact)
{
    public bool IsValid => Enum.IsDefined(Stage) && Variant.IsValid && Artifact.IsValid;
}

public sealed class ShaderProgramVariantDefinition
{
    public ShaderProgramVariantDefinition(
        ShaderProgramVariantId id,
        ShaderProgramId program,
        IEnumerable<ShaderProgramVariantAssignment> assignments,
        string? label = null)
    {
        if (!id.IsValid)
            throw new ArgumentException("The program-variant identity is invalid.", nameof(id));
        if (!program.IsValid)
            throw new ArgumentException("The program identity is invalid.", nameof(program));
        ArgumentNullException.ThrowIfNull(assignments);

        Id = id;
        Program = program;
        Label = string.IsNullOrWhiteSpace(label) ? null : label;
        Assignments = new ReadOnlyCollection<ShaderProgramVariantAssignment>(assignments.ToArray());
    }

    public ShaderProgramVariantId Id { get; }
    public ShaderProgramId Program { get; }
    public string? Label { get; }
    public IReadOnlyList<ShaderProgramVariantAssignment> Assignments { get; }
}

public sealed class ShaderProgramVariant
{
    public ShaderProgramVariant(
        ShaderProgramVariantId id,
        ShaderProgramId program,
        string compositionFingerprint,
        IEnumerable<ShaderProgramVariantAssignment> assignments,
        string? label = null)
    {
        if (!id.IsValid)
            throw new ArgumentException("The program-variant identity is invalid.", nameof(id));
        if (!program.IsValid)
            throw new ArgumentException("The program identity is invalid.", nameof(program));
        ArgumentException.ThrowIfNullOrWhiteSpace(compositionFingerprint);
        ArgumentNullException.ThrowIfNull(assignments);

        Id = id;
        Program = program;
        CompositionFingerprint = compositionFingerprint;
        Label = string.IsNullOrWhiteSpace(label) ? null : label;
        Assignments = new ReadOnlyCollection<ShaderProgramVariantAssignment>(assignments.ToArray());
    }

    public ShaderProgramVariantId Id { get; }
    public ShaderProgramId Program { get; }
    public string CompositionFingerprint { get; }
    public string? Label { get; }
    public IReadOnlyList<ShaderProgramVariantAssignment> Assignments { get; }
}
