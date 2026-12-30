using System.Collections.ObjectModel;

namespace TKingEngine.Internal.Shader.Domain;

public enum ShaderVariantTargetKind
{
    SourceAsset,
    Program
}

public readonly record struct ShaderVariantTarget
{
    private ShaderVariantTarget(
        ShaderVariantTargetKind kind,
        ShaderSourceAssetId?    sourceAsset,
        ShaderProgramDomainId?  program
        )
    {
        Kind        = kind;
        SourceAsset = sourceAsset;
        Program     = program;
    }

    public ShaderVariantTargetKind Kind { get; }

    public ShaderSourceAssetId? SourceAsset { get; }

    public ShaderProgramDomainId? Program { get; }

    public bool IsValid
        => Kind switch
        {
            ShaderVariantTargetKind.SourceAsset => SourceAsset?.IsValid == true && Program is null,
            ShaderVariantTargetKind.Program => Program?.IsValid == true && SourceAsset is null,
            _ => false
        };

    public static ShaderVariantTarget ForSourceAsset(ShaderSourceAssetId sourceAsset)
        => new(ShaderVariantTargetKind.SourceAsset, sourceAsset, null);

    public static ShaderVariantTarget ForProgram(ShaderProgramDomainId program)
        => new(ShaderVariantTargetKind.Program, null, program);
}

/// <summary>
///     A named configuration of a logical shader asset or program.
/// </summary>
/// <remarks>
///     Variant identity, validation and lifecycle management are deferred to the variant phase.
/// </remarks>
public interface IShaderVariant
{
    ShaderVariantId Id { get; }

    ShaderVariantTarget Target { get; }

    IReadOnlyDictionary<string, string> Parameters { get; }

    ShaderVariantDefineSet Configuration { get; }

    string ConfigurationFingerprint { get; }

    string? Label { get; }
}

public sealed class ShaderVariant : IShaderVariant
{

    public ShaderVariantId Id { get; }

    public ShaderVariantTarget Target { get; }

    public IReadOnlyDictionary<string, string> Parameters { get; }

    public ShaderVariantDefineSet Configuration { get; }

    public string ConfigurationFingerprint { get; }

    public string? Label { get; }
    public ShaderVariant(
        ShaderVariantId                      id,
        ShaderVariantTarget                  target,
        IReadOnlyDictionary<string, string>? parameters = null,
        string?                              label = null
        )
        : this(
            id,
            target,
            new ShaderVariantDefineSet((parameters ?? new Dictionary<string, string>())
                .Select(static pair => new ShaderDefine(pair.Key, pair.Value))
            ),
            label,
            parameters
            )
    {
    }

    public ShaderVariant(
        ShaderVariantId        id,
        ShaderVariantTarget    target,
        ShaderVariantDefineSet configuration,
        string?                label = null
        )
        : this(id, target, configuration, label,
            configuration.Defines
                .Where(static define => define.HasValue)
                .ToDictionary(
                static define => define.Name,
                static define => define.Value!,
                StringComparer.Ordinal
                )
        )
    {
    }

    private ShaderVariant(
        ShaderVariantId                      id,
        ShaderVariantTarget                  target,
        ShaderVariantDefineSet               configuration,
        string?                              label,
        IReadOnlyDictionary<string, string>? parameters
        )
    {
        if (!id.IsValid)
            throw new ArgumentException(
                "The variant identity is invalid.",
                nameof(id)
                );

        if (!target.IsValid)
            throw new ArgumentException(
                "The variant target is invalid.",
                nameof(target)
                );

        ArgumentNullException.ThrowIfNull(configuration);

        Id                       = id;
        Target                   = target;
        Parameters               = new ReadOnlyDictionary<string, string>(
            new Dictionary<string, string>(parameters ?? new Dictionary<string, string>(), StringComparer.Ordinal)
            );
        Configuration            = configuration;
        ConfigurationFingerprint = configuration.Fingerprint;
        Label                    = string.IsNullOrWhiteSpace(label) ? null : label;
    }
}
