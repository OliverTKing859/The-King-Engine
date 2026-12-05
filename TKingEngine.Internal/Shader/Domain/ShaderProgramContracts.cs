using System.Collections.ObjectModel;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Domain;

public readonly record struct ShaderProgramArtifactReference(
    ShaderStage Stage,
    ShaderArtifactId Artifact)
{
    public bool IsValid => Enum.IsDefined(Stage) && Artifact.IsValid;
}

public interface IShaderProgramDefinition
{
    ShaderProgramId Id { get; }
    ShaderProgramKind Kind { get; }
    string? Label { get; }
    IReadOnlyList<ShaderProgramArtifactReference> Artifacts { get; }
}

public sealed class GraphicsShaderProgramDefinition : IShaderProgramDefinition
{
    public GraphicsShaderProgramDefinition(
        ShaderProgramId id,
        IEnumerable<ShaderProgramArtifactReference> artifacts,
        string? label = null)
    {
        if (!id.IsValid)
            throw new ArgumentException("The program identity is invalid.", nameof(id));
        ArgumentNullException.ThrowIfNull(artifacts);

        Id = id;
        Kind = ShaderProgramKind.Graphics;
        Label = string.IsNullOrWhiteSpace(label) ? null : label;
        Artifacts = new ReadOnlyCollection<ShaderProgramArtifactReference>(artifacts.ToArray());
    }

    public ShaderProgramId Id { get; }
    public ShaderProgramKind Kind { get; }
    public string? Label { get; }
    public IReadOnlyList<ShaderProgramArtifactReference> Artifacts { get; }
}

public sealed class ComputeShaderProgramDefinition : IShaderProgramDefinition
{
    public ComputeShaderProgramDefinition(
        ShaderProgramId id,
        IEnumerable<ShaderProgramArtifactReference> artifacts,
        string? label = null)
    {
        if (!id.IsValid)
            throw new ArgumentException("The program identity is invalid.", nameof(id));
        ArgumentNullException.ThrowIfNull(artifacts);

        Id = id;
        Kind = ShaderProgramKind.Compute;
        Label = string.IsNullOrWhiteSpace(label) ? null : label;
        Artifacts = new ReadOnlyCollection<ShaderProgramArtifactReference>(artifacts.ToArray());
    }

    public ShaderProgramId Id { get; }
    public ShaderProgramKind Kind { get; }
    public string? Label { get; }
    public IReadOnlyList<ShaderProgramArtifactReference> Artifacts { get; }
}

public enum ShaderProgramDiagnosticSeverity
{
    Error,
    Warning
}

public sealed record ShaderProgramDiagnostic(
    ShaderProgramDiagnosticSeverity Severity,
    string Code,
    string Message,
    ShaderStage? Stage = null,
    ShaderArtifactId? Artifact = null);

public sealed class ShaderProgramCompositionResult
{
    private ShaderProgramCompositionResult(
        bool succeeded,
        IShaderProgram? program,
        IEnumerable<ShaderProgramDiagnostic> diagnostics)
    {
        Succeeded = succeeded;
        Program = program;
        Diagnostics = diagnostics.ToArray();
    }

    public bool Succeeded { get; }
    public IShaderProgram? Program { get; }
    public IReadOnlyList<ShaderProgramDiagnostic> Diagnostics { get; }

    public static ShaderProgramCompositionResult Success(IShaderProgram program)
        => new(true, program, Array.Empty<ShaderProgramDiagnostic>());

    public static ShaderProgramCompositionResult Failure(
        IEnumerable<ShaderProgramDiagnostic> diagnostics)
        => new(false, null, diagnostics);
}
