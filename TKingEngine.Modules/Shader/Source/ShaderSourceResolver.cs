using TKingEngine.Internal.Assets;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Source.Diagnostics;
using TKingEngine.Internal.Shader.Source.References;
using TKingEngine.Internal.Shader.Source.Resolution;

namespace TKingEngine.Modules.Shader.Source;

internal sealed class ShaderSourceResolver : IShaderSourceResolver
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly IAssetLoader _assetLoader;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderSourceResolver(IAssetLoader assetLoader)
        => _assetLoader = assetLoader ?? throw new ArgumentNullException(nameof(assetLoader));

    // ════════════════════════════════════════════════════════════════════════════════
    // RESOLUTION
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderSourceResolution Resolve(
        ShaderSourceReference          reference,
        ShaderSourceResolutionContext? context = null
        )
    {
        string logicalPath;

        try
        {
            logicalPath = ResolveLogicalPath(reference, context);
        }

        catch (Exception exception)
        {
            return ShaderSourceResolution.Failure(new[]
            {
                new ShaderSourceDiagnostic(
                    ShaderSourceDiagnosticSeverity.Error,
                    exception.Message,
                    Code: "InvalidSourceReference"
                    )
                }
            );
        }

        try
        {
            string content = _assetLoader.LoadTextAsset(logicalPath);
            string language = DetectLanguage(logicalPath);
            var asset = new ShaderSourceAsset(
                new ShaderSourceAssetId(logicalPath),
                logicalPath,
                language,
                DetermineProvenance(logicalPath)
                );
            var unit = new ShaderSourceUnit(
                new ShaderSourceUnitId($"raw:{logicalPath}"),
                asset.Id,
                language,
                content,
                format: language,
                declaredStage: null,
                kind: ShaderSourceUnitKind.Raw
                );

            return ShaderSourceResolution.Success(asset, unit);
        }

        catch (Exception exception)
        {
            return ShaderSourceResolution.Failure(new[]
            {
                new ShaderSourceDiagnostic(
                    ShaderSourceDiagnosticSeverity.Error,
                    exception.Message,
                    Code: "SourceResolutionFailed"
                    )
                }
            );
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private static string ResolveLogicalPath(
        ShaderSourceReference          reference,
        ShaderSourceResolutionContext? context
        )
    {
        if (reference.Kind == ShaderSourceReferenceKind.Root
            || reference.Value.Contains("://", StringComparison.Ordinal))
            return NormalizeLogicalPath(reference.Value);

        if (context is null)
            throw new InvalidOperationException(
                $"Relative source reference '{reference.Value}' has no parent source context."
                );

        string parent = context.ParentLogicalPath.Replace('\\', '/');
        int separator = parent.LastIndexOf('/');
        string directory = separator < 0 ? string.Empty : parent[..(separator + 1)];

        return NormalizeLogicalPath(directory + reference.Value);
    }

    private static string NormalizeLogicalPath(string path)
        => path
            .Replace('\\', '/')
            .TrimStart('/');

    private static string DetectLanguage(string path)
        => Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".vert" or ".frag" or ".comp" or ".geom" or ".tesc" or ".tese" or ".glsl" => "GLSL",
            _ => throw new NotSupportedException(
                $"Shader source '{path}' has no registered source-language mapping."
                )
        };

    private static string DetermineProvenance(string logicalPath)
    {
        int separator = logicalPath.IndexOf("://", StringComparison.Ordinal);

        return separator > 0
            ? logicalPath[..separator]
            : "legacy";
    }
}
