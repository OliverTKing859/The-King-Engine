using TKingEngine.API.Module.Shader;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Modules.Shader.Asset
{
    /// <summary>
    ///     Logische, backendfreie Repräsentation eines Shader-Assets.
    /// </summary>
    internal readonly record struct ShaderAsset : IShader
    {
        /// <summary>
        ///     Relativer Asset-Pfad.
        /// </summary>
        public string Path { get; init; }

        /// <summary>
        ///     Shader-Stage des angeforderten Assets.
        /// </summary>
        public ShaderStage Stage { get; init; }

        /// <summary>
        ///     Entry-Point des Shader-Assets.
        /// </summary>
        public string EntryPoint { get; init; }

        public ShaderAsset(
            string      path,
            ShaderStage stage,
            string      entryPoint = "main")
        {
            Path       = path;
            Stage      = stage;
            EntryPoint = entryPoint;
        }
    }
}
