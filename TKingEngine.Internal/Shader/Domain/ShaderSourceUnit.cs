using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Domain;

/// <summary>
///     Concrete shader-source representation that can be used as compilation input.
/// </summary>
/// <remarks>
///     Include resolution and source dependency processing are intentionally outside this contract.
/// </remarks>
public interface IShaderSourceUnit
{
    ShaderSourceUnitId Id { get; }

    ShaderSourceAssetId SourceAsset { get; }

    string Language { get; }

    string? LanguageVersion { get; }

    string? Format { get; }

    string Content { get; }

    ShaderStage? DeclaredStage { get; }
}

public sealed class ShaderSourceUnit : IShaderSourceUnit
{
    public ShaderSourceUnit(
        ShaderSourceUnitId id,
        ShaderSourceAssetId sourceAsset,
        string language,
        string content,
        string? format = null,
        string? languageVersion = null,
        ShaderStage? declaredStage = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(language);
        ArgumentNullException.ThrowIfNull(content);
        if (!id.IsValid)
            throw new ArgumentException("The source-unit identity is invalid.", nameof(id));
        if (!sourceAsset.IsValid)
            throw new ArgumentException("The source-asset identity is invalid.", nameof(sourceAsset));

        Id = id;
        SourceAsset = sourceAsset;
        Language = language;
        LanguageVersion = string.IsNullOrWhiteSpace(languageVersion) ? null : languageVersion;
        Content = content;
        Format = string.IsNullOrWhiteSpace(format) ? null : format;
        DeclaredStage = declaredStage;
    }

    public ShaderSourceUnitId Id { get; }

    public ShaderSourceAssetId SourceAsset { get; }

    public string Language { get; }

    public string? LanguageVersion { get; }

    public string? Format { get; }

    public string Content { get; }

    public ShaderStage? DeclaredStage { get; }
}
