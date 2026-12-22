using System.Collections.ObjectModel;

using TKingEngine.API.Module.Shader;

using IShaderRuntimeArtifactView = TKingEngine.Internal.Shader.Domain.IShaderRuntimeArtifactView;

namespace TKingEngine.Modules.Shader.Facade;

/// <summary>
///     Module-owned mutable runtime view of a registered shader program.
/// </summary>
/// <remarks>
///     The public game API exposes only <see cref="IShaderProgram"/>. Runtime state
///     (status, diagnostics, composition fingerprint and artifact identities) is owned
///     and mutated exclusively by the shader module; it never leaks into the public API
///     surface as a mutable concrete type.
/// </remarks>
internal sealed class ShaderProgramView : IShaderProgram, IShaderRuntimeArtifactView
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderProgramId Id { get; }
    public ShaderProgramKind Kind { get; }
    public string? Label { get; }
    public IReadOnlyDictionary<ShaderStageKind, ShaderStageSource> Stages { get; }
    public ShaderResourceStatus Status { get; set; } = ShaderResourceStatus.Active;
    public ShaderDiagnostics Diagnostics { get; set; } = ShaderDiagnostics.Empty;
    public string CompositionFingerprint { get; set; }

    public IReadOnlyDictionary<ShaderStageKind, string> RuntimeArtifactIds { get; private set; }

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    internal ShaderProgramView(
        ShaderProgramId id,
        ShaderProgramKind kind,
        string? label,
        IReadOnlyDictionary<ShaderStageKind, ShaderStageSource> stages,
        string? compositionFingerprint = null,
        IReadOnlyDictionary<ShaderStageKind, string>? artifactIds = null)
    {
        Id = id;
        Kind = kind;
        Label = label;
        Stages = new ReadOnlyDictionary<ShaderStageKind, ShaderStageSource>(
            new Dictionary<ShaderStageKind, ShaderStageSource>(stages)
        );
        CompositionFingerprint = compositionFingerprint ?? string.Empty;
        RuntimeArtifactIds = new ReadOnlyDictionary<ShaderStageKind, string>(
            new Dictionary<ShaderStageKind, string>(artifactIds ?? new Dictionary<ShaderStageKind, string>())
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // RUNTIME STATE UPDATE
    // ════════════════════════════════════════════════════════════════════════════════
    internal void UpdateRuntime(
        string fingerprint,
        IReadOnlyDictionary<ShaderStageKind, string> artifactIds,
        ShaderResourceStatus status = ShaderResourceStatus.Active,
        ShaderDiagnostics? diagnostics = null)
    {
        CompositionFingerprint = fingerprint;
        RuntimeArtifactIds = new ReadOnlyDictionary<ShaderStageKind, string>(
            new Dictionary<ShaderStageKind, string>(artifactIds)
        );
        Status = status;
        Diagnostics = diagnostics ?? ShaderDiagnostics.Empty;
    }
}

/// <summary>
///     Module-owned mutable runtime view of a registered shader program variant.
/// </summary>
internal sealed class ShaderProgramVariantView : IShaderProgramVariant, IShaderRuntimeArtifactView
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public IShaderProgram Program { get; }
    public ShaderProgramVariantId Id { get; }
    public ShaderVariantConfiguration Configuration { get; }
    public string? Label { get; }
    public ShaderResourceStatus Status { get; set; } = ShaderResourceStatus.Active;
    public ShaderDiagnostics Diagnostics { get; set; } = ShaderDiagnostics.Empty;
    public string CompositionFingerprint { get; set; }

    public IReadOnlyDictionary<ShaderStageKind, string> RuntimeArtifactIds { get; private set; }

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    internal ShaderProgramVariantView(
        IShaderProgram program,
        ShaderProgramVariantId id,
        ShaderVariantConfiguration configuration,
        string? label,
        IReadOnlyDictionary<ShaderStageKind, string>? artifactIds = null,
        string? compositionFingerprint = null)
    {
        Program = program;
        Id = id;
        Configuration = configuration;
        Label = label;
        CompositionFingerprint = compositionFingerprint ?? string.Empty;
        RuntimeArtifactIds = new ReadOnlyDictionary<ShaderStageKind, string>(
            new Dictionary<ShaderStageKind, string>(artifactIds ?? new Dictionary<ShaderStageKind, string>())
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // RUNTIME STATE UPDATE
    // ════════════════════════════════════════════════════════════════════════════════
    internal void UpdateRuntime(
        string fingerprint,
        IReadOnlyDictionary<ShaderStageKind, string> artifactIds,
        ShaderResourceStatus status = ShaderResourceStatus.Active,
        ShaderDiagnostics? diagnostics = null)
    {
        CompositionFingerprint = fingerprint;
        RuntimeArtifactIds = new ReadOnlyDictionary<ShaderStageKind, string>(
            new Dictionary<ShaderStageKind, string>(artifactIds)
        );
        Status = status;
        Diagnostics = diagnostics ?? ShaderDiagnostics.Empty;
    }
}