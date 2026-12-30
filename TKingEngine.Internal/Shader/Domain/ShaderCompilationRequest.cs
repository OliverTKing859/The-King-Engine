using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Domain;

/// <summary>
///     Compiler-neutral description of a requested shader compilation.
/// </summary>
public readonly record struct ShaderCompilationTarget
{
    public ShaderCompilationTarget(
        string  api,
        string  format,
        string? profile = null
        )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(api);
        ArgumentException.ThrowIfNullOrWhiteSpace(format);

        Api     = api;
        Format  = format;
        Profile = string.IsNullOrWhiteSpace(profile) ? null : profile;
    }

    public string Api { get; }

    public string Format { get; }

    public string? Profile { get; }

    public bool IsValid
        => !string.IsNullOrWhiteSpace(Api) && !string.IsNullOrWhiteSpace(Format);
}

public interface IShaderCompilationRequest
{
    ShaderCompilationRequestId Id { get; }

    ShaderSourceUnitId Source { get; }

    /// <summary>
    ///     Source content and metadata associated with <see cref="Source"/>.
    ///     A null value is retained only for compatibility with the phase-2 identity-only constructor.
    /// </summary>
    IShaderSourceUnit? SourceUnit { get; }

    ShaderStage Stage { get; }

    string EntryPoint { get; }

    ShaderCompilationTarget Target { get; }

    ShaderVariantId? Variant { get; }

    ShaderVariantDefineSet? VariantConfiguration { get; }

    ShaderCompilationOptions Options { get; }
}

public sealed class ShaderCompilationRequest : IShaderCompilationRequest
{

    public ShaderCompilationRequestId Id { get; }

    public ShaderSourceUnitId Source { get; }

    public IShaderSourceUnit? SourceUnit { get; }

    public ShaderStage Stage { get; }

    public string EntryPoint { get; }

    public ShaderCompilationTarget Target { get; }

    public ShaderVariantId? Variant { get; }

    public ShaderVariantDefineSet? VariantConfiguration { get; }

    public ShaderCompilationOptions Options { get; }
    public ShaderCompilationRequest(
        ShaderCompilationRequestId id,
        ShaderSourceUnitId         source,
        ShaderStage                stage,
        string                     entryPoint,
        ShaderCompilationTarget    target,
        ShaderVariantId?           variant = null,
        ShaderCompilationOptions?  options = null,
        ShaderVariantDefineSet?    variantConfiguration = null
        )
        : this(
            id,
            source,
            sourceUnit: null,
            stage,
            entryPoint,
            target,
            variant,
            options,
            variantConfiguration
            )
    {
    }

    public ShaderCompilationRequest(
        ShaderCompilationRequestId id,
        IShaderSourceUnit          sourceUnit,
        ShaderStage                stage,
        string                     entryPoint,
        ShaderCompilationTarget    target,
        ShaderVariantId?           variant = null,
        ShaderCompilationOptions?  options = null,
        ShaderVariantDefineSet?    variantConfiguration = null
        )
        : this(
            id,
            sourceUnit.Id,
            sourceUnit,
            stage,
            entryPoint,
            target,
            variant,
            options,
            variantConfiguration
            )
    {
    }

    private ShaderCompilationRequest(
        ShaderCompilationRequestId id,
        ShaderSourceUnitId         source,
        IShaderSourceUnit?         sourceUnit,
        ShaderStage                stage,
        string                     entryPoint,
        ShaderCompilationTarget    target,
        ShaderVariantId?           variant,
        ShaderCompilationOptions?  options,
        ShaderVariantDefineSet?    variantConfiguration
        )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint);
        if (!id.IsValid)
            throw new ArgumentException(
                "The compilation-request identity is invalid.",
                nameof(id)
                );

        if (!source.IsValid)
            throw new ArgumentException(
                "The source-unit identity is invalid.",
                nameof(source)
                );

        if (!target.IsValid)
            throw new ArgumentException(
                "The compilation target is invalid.",
                nameof(target)
                );

        if (sourceUnit is not null && sourceUnit.Id != source)
            throw new ArgumentException(
                "The source-unit identity does not match the request.",
                nameof(sourceUnit)
                );

        if (variantConfiguration is not null && variant is null)
            throw new ArgumentException(
                "Variant configuration requires a variant identity.",
                nameof(variantConfiguration)
                );

        Id                   = id;
        Source               = source;
        SourceUnit           = sourceUnit;
        Stage                = stage;
        EntryPoint           = entryPoint;
        Target               = target;
        Variant              = variant;
        VariantConfiguration = variantConfiguration;
        ShaderCompilationOptions baseOptions = options ?? new ShaderCompilationOptions();
        Options = variantConfiguration?.MergeInto(baseOptions) ?? baseOptions;
    }
}
