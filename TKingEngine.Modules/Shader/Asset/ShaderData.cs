using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Modules.Shader.Asset
{
    /// <summary>
    ///     Logical, backend-free representation of a shader asset.
    /// </summary>
    internal readonly record struct ShaderData
    {
        /// <summary>
        ///     Domain representation of the logical source asset.
        /// </summary>
        public ShaderSourceAsset SourceAsset { get; init; }

        /// <summary>
        ///     Relative asset path.
        /// </summary>
        public string Path => SourceAsset.LogicalPath;

        /// <summary>
        ///     Shader stage of the requested asset.
        /// </summary>
        public ShaderStage Stage { get; init; }

        /// <summary>
        ///     Entry point of the shader asset.
        /// </summary>
        public string EntryPoint { get; init; }

        public ShaderData(
            string      path,
            ShaderStage stage,
            string      entryPoint = "main"
            )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(path);
            ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint);

            SourceAsset = new ShaderSourceAsset(new ShaderSourceAssetId(path), path);
            Stage       = stage;
            EntryPoint  = entryPoint;
        }
    }
}
