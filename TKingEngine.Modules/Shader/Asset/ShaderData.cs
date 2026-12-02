using TKingEngine.Internal.Shader.Stage;
using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Modules.Shader.Asset
{
    /// <summary>
    ///     Logische, backendfreie Repräsentation eines Shader-Assets.
    /// </summary>
    internal readonly record struct ShaderData
    {
        /// <summary>
        ///     Domain representation of the logical source asset.
        /// </summary>
        public ShaderSourceAsset SourceAsset { get; init; }

        /// <summary>
        ///     Relativer Asset-Pfad.
        /// </summary>
        public string Path => SourceAsset.LogicalPath;

        /// <summary>
        ///     Shader-Stage des angeforderten Assets.
        /// </summary>
        public ShaderStage Stage { get; init; }

        /// <summary>
        ///     Entry-Point des Shader-Assets.
        /// </summary>
        public string EntryPoint { get; init; }

        public ShaderData(
            string      path,
            ShaderStage stage,
            string      entryPoint = "main")
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(path);
            ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint);

            SourceAsset = new ShaderSourceAsset(
                new ShaderSourceAssetId(path),
                path);
            Stage      = stage;
            EntryPoint = entryPoint;
        }
    }
}
