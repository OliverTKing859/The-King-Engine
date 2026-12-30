using System.Collections.ObjectModel;

using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Domain;

public readonly record struct ShaderProgramArtifactReference(
    ShaderStage      Stage,
    ShaderArtifactId Artifact
    )
{
    public bool IsValid => Enum.IsDefined(Stage) && Artifact.IsValid;
}

/// <summary>
///     Engine-internal definition of a shader program over compiled artifact references.
/// </summary>
/// <remarks>
///     Input of the program composition phase. Unlike the public API program definitions,
///     which carry stage source descriptions, these definitions reference resolved artifacts.
/// </remarks>
public interface IShaderProgramDefinition
{
    ShaderProgramDomainId Id { get; }
    ShaderProgramExecutionKind Kind { get; }
    string? Label { get; }
    IReadOnlyList<ShaderProgramArtifactReference> Artifacts { get; }
}

/// <summary>Graphics-kind engine-internal program definition over artifact references.</summary>
public sealed class GraphicsShaderProgramArtifactDefinition : IShaderProgramDefinition
{

    public ShaderProgramDomainId Id { get; }
    public ShaderProgramExecutionKind Kind { get; }
    public string? Label { get; }
    public IReadOnlyList<ShaderProgramArtifactReference> Artifacts { get; }
    public GraphicsShaderProgramArtifactDefinition(
        ShaderProgramDomainId                       id,
        IEnumerable<ShaderProgramArtifactReference> artifacts,
        string?                                     label = null
        )
    {
        if (!id.IsValid)
            throw new ArgumentException(
                "The program identity is invalid.",
                nameof(id)
                );

        ArgumentNullException.ThrowIfNull(artifacts);

        Id        = id;
        Kind      = ShaderProgramExecutionKind.Graphics;
        Label     = string.IsNullOrWhiteSpace(label) ? null : label;
        Artifacts = new ReadOnlyCollection<ShaderProgramArtifactReference>(artifacts.ToArray());
    }
}

/// <summary>Compute-kind engine-internal program definition over artifact references.</summary>
public sealed class ComputeShaderProgramArtifactDefinition : IShaderProgramDefinition
{

    public ShaderProgramDomainId Id { get; }
    public ShaderProgramExecutionKind Kind { get; }
    public string? Label { get; }
    public IReadOnlyList<ShaderProgramArtifactReference> Artifacts { get; }
    public ComputeShaderProgramArtifactDefinition(
        ShaderProgramDomainId                       id,
        IEnumerable<ShaderProgramArtifactReference> artifacts,
        string?                                     label = null
        )
    {
        if (!id.IsValid)
            throw new ArgumentException(
                "The program identity is invalid.",
                nameof(id)
                );

        ArgumentNullException.ThrowIfNull(artifacts);

        Id        = id;
        Kind      = ShaderProgramExecutionKind.Compute;
        Label     = string.IsNullOrWhiteSpace(label) ? null : label;
        Artifacts = new ReadOnlyCollection<ShaderProgramArtifactReference>(artifacts.ToArray());
    }
}

public enum ShaderProgramDiagnosticSeverity
{
    Error,
    Warning
}

public sealed record ShaderProgramDiagnostic(
    ShaderProgramDiagnosticSeverity Severity,
    string                          Code,
    string                          Message,
    ShaderStage?                    Stage = null,
    ShaderArtifactId?               Artifact = null
    );

public sealed class ShaderProgramCompositionResult
{

    public bool Succeeded { get; }
    public IComposedShaderProgram? Program { get; }
    public IReadOnlyList<ShaderProgramDiagnostic> Diagnostics { get; }
    private ShaderProgramCompositionResult(
        bool                                 succeeded,
        IComposedShaderProgram?              program,
        IEnumerable<ShaderProgramDiagnostic> diagnostics
        )
    {
        Succeeded   = succeeded;
        Program     = program;
        Diagnostics = diagnostics.ToArray();
    }

    public static ShaderProgramCompositionResult Success(IComposedShaderProgram program)
        => new(true, program, Array.Empty<ShaderProgramDiagnostic>());

    public static ShaderProgramCompositionResult Failure(
        IEnumerable<ShaderProgramDiagnostic> diagnostics
        )
        => new(false, null, diagnostics);
}
