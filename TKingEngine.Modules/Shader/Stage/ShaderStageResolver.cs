using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Modules.Shader.Stage
{
    /// <summary>
    ///     Resolves the internal shader stage from a shader asset path.
    /// </summary>
    internal sealed class ShaderStageResolver
    {
        public ShaderStage Resolve(string assetPath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assetPath);

            string normalizedPath = assetPath.Replace(Path.DirectorySeparatorChar, '/');
            string stageExtension = ResolveStageExtension(normalizedPath);

            return stageExtension switch
            {
                ".vert" => ShaderStage.Vertex,
                ".tesc" => ShaderStage.TessellationControl,
                ".tese" => ShaderStage.TessellationEvaluation,
                ".geom" => ShaderStage.Geometry,
                ".frag" => ShaderStage.Fragment,
                ".comp" => ShaderStage.Compute,
                _ => throw new NotSupportedException(
                    $"Shader asset path '{assetPath}' uses an unsupported shader stage extension."
                    )
            };

            static string ResolveStageExtension(string path)
            {
                string extension = Path.GetExtension(path);

                if (!extension.Equals(".spv", StringComparison.OrdinalIgnoreCase))
                    return extension.ToLowerInvariant();

                string pathWithoutSpirvExtension = path[..^extension.Length];

                return Path.GetExtension(pathWithoutSpirvExtension).ToLowerInvariant();
            }
        }
    }
}
