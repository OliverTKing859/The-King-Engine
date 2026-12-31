using System.Collections.ObjectModel;

using TKingEngine.API.Module.Shader;

using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Modules.Shader.Facade.View.Variant;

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
        IShaderProgram                                program,
        ShaderProgramVariantId                        id,
        ShaderVariantConfiguration                    configuration,
        string?                                       label,
        IReadOnlyDictionary<ShaderStageKind, string>? artifactIds = null,
        string?                                       compositionFingerprint = null
        )
    {
        Program                = program;
        Id                     = id;
        Configuration          = configuration;
        Label                  = label;
        CompositionFingerprint = compositionFingerprint ?? string.Empty;
        RuntimeArtifactIds     = new ReadOnlyDictionary<ShaderStageKind, string>(
            new Dictionary<ShaderStageKind, string>(artifactIds ?? new Dictionary<ShaderStageKind, string>())
            );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // RUNTIME STATE UPDATE
    // ════════════════════════════════════════════════════════════════════════════════
    internal void UpdateRuntime(
        string                                       fingerprint,
        IReadOnlyDictionary<ShaderStageKind, string> artifactIds,
        ShaderResourceStatus                         status = ShaderResourceStatus.Active,
        ShaderDiagnostics?                           diagnostics = null
        )
    {
        CompositionFingerprint = fingerprint;
        RuntimeArtifactIds = new ReadOnlyDictionary<ShaderStageKind, string>(
            new Dictionary<ShaderStageKind, string>(artifactIds)
            );
        Status = status;
        Diagnostics = diagnostics ?? ShaderDiagnostics.Empty;
    }
}

