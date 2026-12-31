using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Source.Dependencies;
using TKingEngine.Internal.Shader.Source.Diagnostics;

namespace TKingEngine.Internal.Shader.Source.Results;

/// <summary>Concrete result of processing a shader source root.</summary>
public sealed class ShaderSourceProcessingResult : IShaderSourceProcessingResult
{
    public IShaderSourceAsset RootAsset { get; }

    public IShaderSourceUnit RawRootSource { get; }

    public IShaderSourceUnit ProcessedRootSource { get; }

    public IShaderDependencyGraph Dependencies { get; }

    public IReadOnlyList<ShaderSourceDiagnostic> Diagnostics { get; }

    public IReadOnlyDictionary<string, string> Metadata { get; }

    public bool Succeeded
        => Diagnostics.All(static diagnostic => diagnostic.Severity != ShaderSourceDiagnosticSeverity.Error);

    public ShaderSourceProcessingResult(
        IShaderSourceAsset                   rootAsset,
        IShaderSourceUnit                    rawRootSource,
        IShaderSourceUnit                    processedRootSource,
        IShaderDependencyGraph               dependencies,
        IEnumerable<ShaderSourceDiagnostic>  diagnostics,
        IReadOnlyDictionary<string, string>? metadata = null
        )
    {
        ArgumentNullException.ThrowIfNull(rootAsset);
        ArgumentNullException.ThrowIfNull(rawRootSource);
        ArgumentNullException.ThrowIfNull(processedRootSource);
        ArgumentNullException.ThrowIfNull(dependencies);
        ArgumentNullException.ThrowIfNull(diagnostics);

        RootAsset           = rootAsset;
        RawRootSource       = rawRootSource;
        ProcessedRootSource = processedRootSource;
        Dependencies        = dependencies;
        Diagnostics         = diagnostics.ToArray();
        Metadata            = new Dictionary<string, string>(
            metadata ?? new Dictionary<string, string>(),
            StringComparer.Ordinal
            );
    }
}