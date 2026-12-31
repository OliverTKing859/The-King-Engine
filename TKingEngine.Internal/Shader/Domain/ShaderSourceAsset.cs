namespace TKingEngine.Internal.Shader.Domain;

/// <summary>
///     Logical identity and provenance of a shader source asset.
/// </summary>
/// <remarks>
///     A source asset is not the source text and is not tied to a physical file.
/// </remarks>
public interface IShaderSourceAsset
{
    ShaderSourceAssetId Id { get; }

    string LogicalPath { get; }

    string? SourceLanguage { get; }

    string? Provenance { get; }
}

public sealed class ShaderSourceAsset : IShaderSourceAsset
{

    public ShaderSourceAssetId Id { get; }

    public string LogicalPath { get; }

    public string? SourceLanguage { get; }

    public string? Provenance { get; }
    public ShaderSourceAsset(
        ShaderSourceAssetId id,
        string              logicalPath,
        string?             sourceLanguage = null,
        string?             provenance = null
        )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logicalPath);
        if (!id.IsValid)
            throw new ArgumentException(
                "The source-asset identity is invalid.",
                nameof(id)
                );

        Id             = id;
        LogicalPath    = logicalPath;
        SourceLanguage = string.IsNullOrWhiteSpace(sourceLanguage) ? null : sourceLanguage;
        Provenance     = string.IsNullOrWhiteSpace(provenance) ? null : provenance;
    }
}
