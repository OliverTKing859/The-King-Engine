using System.Collections.ObjectModel;

using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Domain;

/// <summary>
///     Execution classification of an engine-internal shader program.
/// </summary>
/// <remarks>
///     Drives stage composition and validation inside the shader domain; the public
///     API exposes its own program kind contract separately.
/// </remarks>
public enum ShaderProgramExecutionKind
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
///     Engine-internal contract of a shader program composed from compiled stage artifacts.
/// </summary>
/// <remarks>
///     <para>
///         This is the engine's working model of a program: identity, execution kind,
///         composition state, fingerprint and the per-stage artifact identities. It is
///         deliberately distinct from the public API program view, which only exposes
///         stable, game-facing information.
///     </para>
///     <para>
///         Stage composition and validation are intentionally deferred to the program phase.
///     </para>
/// </remarks>
public interface IComposedShaderProgram
{
    ShaderProgramDomainId Id { get; }

    ShaderProgramExecutionKind Kind { get; }

    string? Label { get; }

    ShaderProgramState State { get; }

    string CompositionFingerprint { get; }

    IReadOnlyDictionary<ShaderStage, ShaderArtifactId> Artifacts { get; }
}

/// <summary>
///     Base entity of the engine-internal composed shader program model.
/// </summary>
/// <remarks>
///     The unrestricted constructor produces an <see cref="ShaderProgramState.Uncomposed"/>
///     program; the protected constructor produces a validated program and is used by the
///     graphics and compute specializations.
/// </remarks>
public class ComposedShaderProgram : IComposedShaderProgram
{

    public ShaderProgramDomainId Id { get; }

    public ShaderProgramExecutionKind Kind { get; }

    public string? Label { get; }

    public ShaderProgramState State { get; }

    public string CompositionFingerprint { get; }

    public IReadOnlyDictionary<ShaderStage, ShaderArtifactId> Artifacts { get; }
    public ComposedShaderProgram(
        ShaderProgramDomainId      id,
        ShaderProgramExecutionKind kind,
        string?                    label = null
        )
        : this(id, kind, label, ShaderProgramState.Uncomposed, string.Empty,
            new Dictionary<ShaderStage, ShaderArtifactId>()
        )
    {
    }

    protected ComposedShaderProgram(
        ShaderProgramDomainId                              id,
        ShaderProgramExecutionKind                         kind,
        string?                                            label,
        ShaderProgramState                                 state,
        string                                             compositionFingerprint,
        IReadOnlyDictionary<ShaderStage, ShaderArtifactId> artifacts
        )
    {
        if (!id.IsValid)
            throw new ArgumentException(
                "The program identity is invalid.",
                nameof(id)
                );

        if (state == ShaderProgramState.Valid)
            ArgumentException.ThrowIfNullOrWhiteSpace(compositionFingerprint);
        ArgumentNullException.ThrowIfNull(artifacts);

        Id                     = id;
        Kind                   = kind;
        Label                  = string.IsNullOrWhiteSpace(label) ? null : label;
        State                  = state;
        CompositionFingerprint = compositionFingerprint;
        Artifacts              = new ReadOnlyDictionary<ShaderStage, ShaderArtifactId>(
            new Dictionary<ShaderStage, ShaderArtifactId>(artifacts)
            );
    }
}

/// <summary>Validated graphics-kind composed shader program.</summary>
public sealed class GraphicsShaderProgram : ComposedShaderProgram
{
    public GraphicsShaderProgram(
        ShaderProgramDomainId                              id,
        string?                                            label,
        string                                             compositionFingerprint,
        IReadOnlyDictionary<ShaderStage, ShaderArtifactId> artifacts
        )
        : base(id, ShaderProgramExecutionKind.Graphics, label, ShaderProgramState.Valid,
            compositionFingerprint, artifacts
        )
    {
    }
}

/// <summary>Validated compute-kind composed shader program.</summary>
public sealed class ComputeShaderProgram : ComposedShaderProgram
{
    public ComputeShaderProgram(
        ShaderProgramDomainId                              id,
        string?                                            label,
        string                                             compositionFingerprint,
        IReadOnlyDictionary<ShaderStage, ShaderArtifactId> artifacts
        )
        : base(id, ShaderProgramExecutionKind.Compute, label, ShaderProgramState.Valid,
            compositionFingerprint, artifacts
        )
    {
    }
}
