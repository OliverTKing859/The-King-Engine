using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Internal.Shader.Source;

public enum ShaderSourceReferenceKind
{
    Root,
    Include,
    Import
}

public enum ShaderDependencyResolutionStatus
{
    Resolved,
    Missing,
    Invalid,
    CycleDetected,
    ProcessingFailed
}

public readonly record struct ShaderSourceReference
{
    public ShaderSourceReference(string value, ShaderSourceReferenceKind kind)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
        Kind  = kind;
    }

    public string Value { get; }

    public ShaderSourceReferenceKind Kind { get; }
}

public sealed record ShaderSourceResolutionContext(
    ShaderSourceAssetId       ParentAsset,
    string                    ParentLogicalPath,
    string?                   ParentProvenance,
    ShaderSourceReferenceKind ReferenceKind
);

public sealed class ShaderSourceResolution
{

    public bool Succeeded { get; }

    public IShaderSourceAsset? Asset { get; }

    public IShaderSourceUnit? Unit { get; }

    public IReadOnlyList<ShaderSourceDiagnostic> Diagnostics { get; }
    private ShaderSourceResolution(
        bool                                  succeeded,
        IShaderSourceAsset?                   asset,
        IShaderSourceUnit?                    unit,
        IReadOnlyList<ShaderSourceDiagnostic> diagnostics
    )
    {
        Succeeded   = succeeded;
        Asset       = asset;
        Unit        = unit;
        Diagnostics = diagnostics;
    }

    public static ShaderSourceResolution Success(
        IShaderSourceAsset asset,
        IShaderSourceUnit  unit
    )
        => new(true, asset, unit, Array.Empty<ShaderSourceDiagnostic>());

    public static ShaderSourceResolution Failure(
        IEnumerable<ShaderSourceDiagnostic> diagnostics
    )
    {
        ShaderSourceDiagnostic[] values = diagnostics.ToArray();

        return new(false, null, null, values);
    }
}

public sealed record ShaderSourceDependencyNode(
    ShaderSourceUnitId               Unit,
    ShaderSourceAssetId              Asset,
    string                           LogicalPath,
    string                           Language,
    string?                          Provenance,
    ShaderDependencyResolutionStatus Status
);

public sealed record ShaderSourceDependencyEdge(
    ShaderSourceUnitId               Source,
    ShaderSourceUnitId?              Target,
    ShaderSourceReference            Reference,
    int?                             Line,
    int?                             Column,
    ShaderDependencyResolutionStatus Status
);

public interface IShaderDependencyGraph
{
    IReadOnlyCollection<ShaderSourceDependencyNode> Nodes { get; }

    IReadOnlyCollection<ShaderSourceDependencyEdge> Edges { get; }

    IReadOnlyCollection<IReadOnlyList<ShaderSourceUnitId>> Cycles { get; }

    IReadOnlyCollection<ShaderSourceUnitId> GetTransitiveDependencies(
        ShaderSourceUnitId root
    );
}

public interface IShaderSourceResolver
{
    ShaderSourceResolution Resolve(
        ShaderSourceReference          reference,
        ShaderSourceResolutionContext? context = null
    );
}

public sealed record ShaderSourceProcessingFragment(
    string                                         Content,
    IReadOnlyList<ShaderSourceReferenceOccurrence> References
);

public sealed record ShaderSourceReferenceOccurrence(
    ShaderSourceReference Reference,
    int?                  Line,
    int?                  Column
);

public interface IShaderSourceProcessor
{
    string Language { get; }

    ShaderSourceProcessingFragment Process(IShaderSourceUnit sourceUnit);
}

public interface IShaderSourceProcessorRegistry
{
    IShaderSourceProcessor Resolve(string language);
}

public interface IShaderSourceProcessingService
{
    ShaderSourceProcessingResult Process(ShaderSourceReference root);
}

public interface IShaderSourceProcessingResult
{
    IShaderSourceAsset RootAsset { get; }

    IShaderSourceUnit RawRootSource { get; }

    IShaderSourceUnit ProcessedRootSource { get; }

    IShaderDependencyGraph Dependencies { get; }

    IReadOnlyList<ShaderSourceDiagnostic> Diagnostics { get; }

    IReadOnlyDictionary<string, string> Metadata { get; }

    bool Succeeded { get; }
}

public enum ShaderSourceDiagnosticSeverity
{
    Info,
    Warning,
    Error
}

public sealed record ShaderSourceDiagnostic(
    ShaderSourceDiagnosticSeverity Severity,
    string                         Message,
    ShaderSourceUnitId?            SourceUnit = null,
    int?                           Line = null,
    int?                           Column = null,
    string?                        Code = null
);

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
