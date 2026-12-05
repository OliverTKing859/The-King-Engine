using System.Collections.ObjectModel;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Domain;

public enum ShaderProgramKind
{
    Graphics,
    Compute
}

public enum ShaderProgramState
{
    Uncomposed,
    Valid
}

/// <summary>
///     Logical shader program identity and execution kind.
/// </summary>
/// <remarks>
///     Stage composition and validation are intentionally deferred to the program phase.
/// </remarks>
public interface IShaderProgram
{
    ShaderProgramId Id { get; }

    ShaderProgramKind Kind { get; }

    string? Label { get; }

    ShaderProgramState State { get; }

    string CompositionFingerprint { get; }

    IReadOnlyDictionary<ShaderStage, ShaderArtifactId> Artifacts { get; }
}

public class ShaderProgram : IShaderProgram
{
    public ShaderProgram(ShaderProgramId id, ShaderProgramKind kind, string? label = null)
        : this(id, kind, label, ShaderProgramState.Uncomposed, string.Empty,
            new Dictionary<ShaderStage, ShaderArtifactId>())
    { }

    protected ShaderProgram(
        ShaderProgramId id,
        ShaderProgramKind kind,
        string? label,
        ShaderProgramState state,
        string compositionFingerprint,
        IReadOnlyDictionary<ShaderStage, ShaderArtifactId> artifacts)
    {
        if (!id.IsValid)
            throw new ArgumentException("The program identity is invalid.", nameof(id));
        if (state == ShaderProgramState.Valid)
            ArgumentException.ThrowIfNullOrWhiteSpace(compositionFingerprint);
        ArgumentNullException.ThrowIfNull(artifacts);

        Id = id;
        Kind = kind;
        Label = string.IsNullOrWhiteSpace(label) ? null : label;
        State = state;
        CompositionFingerprint = compositionFingerprint;
        Artifacts = new ReadOnlyDictionary<ShaderStage, ShaderArtifactId>(
            new Dictionary<ShaderStage, ShaderArtifactId>(artifacts));
    }

    public ShaderProgramId Id { get; }

    public ShaderProgramKind Kind { get; }

    public string? Label { get; }

    public ShaderProgramState State { get; }

    public string CompositionFingerprint { get; }

    public IReadOnlyDictionary<ShaderStage, ShaderArtifactId> Artifacts { get; }
}

public sealed class GraphicsShaderProgram : ShaderProgram
{
    public GraphicsShaderProgram(
        ShaderProgramId id,
        string? label,
        string compositionFingerprint,
        IReadOnlyDictionary<ShaderStage, ShaderArtifactId> artifacts)
        : base(id, ShaderProgramKind.Graphics, label, ShaderProgramState.Valid,
            compositionFingerprint, artifacts)
    { }
}

public sealed class ComputeShaderProgram : ShaderProgram
{
    public ComputeShaderProgram(
        ShaderProgramId id,
        string? label,
        string compositionFingerprint,
        IReadOnlyDictionary<ShaderStage, ShaderArtifactId> artifacts)
        : base(id, ShaderProgramKind.Compute, label, ShaderProgramState.Valid,
            compositionFingerprint, artifacts)
    { }
}
