using System.Collections.ObjectModel;

using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Source.Dependencies;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Domain;

/// <summary>
///     Immutable, compiler-produced shader output in a neutral domain representation.
/// </summary>
public interface IShaderArtifact
{
    ShaderArtifactId Id { get; }

    ShaderCompilationRequestId? Request { get; }

    ShaderStage Stage { get; }

    string EntryPoint { get; }

    ShaderArtifactFormat Format { get; }

    ReadOnlyMemory<byte> Data { get; }

    ShaderArtifactMetadata Metadata { get; }
}

public readonly record struct ShaderArtifactFormat
{
    public ShaderArtifactFormat(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    public string Value { get; }

    public bool IsValid => !string.IsNullOrWhiteSpace(Value);

    public override string ToString() => Value ?? string.Empty;
}

public sealed class ShaderArtifact : IShaderArtifact
{

    public ShaderArtifactId Id { get; }

    public ShaderCompilationRequestId? Request { get; }

    public ShaderStage Stage { get; }

    public string EntryPoint { get; }

    public ShaderArtifactFormat Format { get; }

    public ReadOnlyMemory<byte> Data { get; }

    public ShaderArtifactMetadata Metadata { get; }
    public ShaderArtifact(
        ShaderArtifactId            id,
        ShaderCompilationRequestId? request,
        ShaderStage                 stage,
        string                      entryPoint,
        ShaderArtifactFormat        format,
        ReadOnlyMemory<byte>        data,
        ShaderArtifactMetadata?     metadata = null
        )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint);
        if (!id.IsValid)
            throw new ArgumentException(
                "The artifact identity is invalid.",
                nameof(id)
                );

        if (!format.IsValid)
            throw new ArgumentException(
                "The artifact format is invalid.",
                nameof(format)
                );

        Id         = id;
        Request    = request;
        Stage      = stage;
        EntryPoint = entryPoint;
        Format     = format;
        Data       = data.ToArray();
        Metadata   = metadata ?? ShaderArtifactMetadata.Empty;
    }
}

/// <summary>Immutable provenance and compilation information for an artifact.</summary>
public sealed class ShaderArtifactMetadata
{
    public static ShaderArtifactMetadata Empty { get; } = new();

    public ShaderSourceAssetId? SourceAsset { get; }
    public ShaderSourceUnitId? SourceUnit { get; }
    public string? LogicalPath { get; }
    public string? ProcessedSourceFingerprint { get; }
    public ShaderCompilerIdentity? Compiler { get; }
    public ShaderCompilationTarget? Target { get; }
    public ShaderCompilationOptions? Options { get; }
    public ShaderVariantId? Variant { get; }
    public string? VariantConfigurationFingerprint { get; }
    public IReadOnlyList<ShaderArtifactDependency> Dependencies { get; }
    public bool IsLegacy { get; }

    public ShaderArtifactMetadata(
        ShaderSourceAssetId?                   sourceAsset = null,
        ShaderSourceUnitId?                    sourceUnit = null,
        string?                                logicalPath = null,
        string?                                processedSourceFingerprint = null,
        ShaderCompilerIdentity?                compiler = null,
        ShaderCompilationTarget?               target = null,
        ShaderCompilationOptions?              options = null,
        ShaderVariantId?                       variant = null,
        IEnumerable<ShaderArtifactDependency>? dependencies = null,
        bool                                   isLegacy = false,
        string?                                variantConfigurationFingerprint = null
        )
    {
        SourceAsset                     = sourceAsset;
        SourceUnit                      = sourceUnit;
        LogicalPath                     = string.IsNullOrWhiteSpace(logicalPath) ? null : logicalPath;
        ProcessedSourceFingerprint      = string.IsNullOrWhiteSpace(processedSourceFingerprint)
            ? null : processedSourceFingerprint;
        Compiler                        = compiler;
        Target                          = target;
        Options                         = options is null ? null : new ShaderCompilationOptions(
            options.Optimization, options.GenerateDebugInfo, options.WarningsAsErrors, options.Defines
            );
        Variant                         = variant;
        VariantConfigurationFingerprint = string.IsNullOrWhiteSpace(variantConfigurationFingerprint)
            ? null : variantConfigurationFingerprint;
        Dependencies                    = new ReadOnlyCollection<ShaderArtifactDependency>(
            (dependencies ?? Enumerable.Empty<ShaderArtifactDependency>()).ToArray()
            );
        IsLegacy                        = isLegacy;
    }

    private ShaderArtifactMetadata() : this(isLegacy: false)
    {
    }
}

public sealed record ShaderArtifactDependency(
    ShaderSourceUnitId               Unit,
    ShaderSourceAssetId              Asset,
    string                           LogicalPath,
    string?                          ContentFingerprint,
    ShaderDependencyResolutionStatus Status
    );
