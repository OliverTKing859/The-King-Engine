using TKingEngine.API.Module.Shader.Stage;

namespace TKingEngine.API.Module.Shader
{
    /// <summary>
    ///     Logische, backendfreie Repräsentation eines Shader-Assets.
    /// </summary>
    public readonly record struct ShaderAsset
    {
        /// <summary>
        ///     Logische Asset-Identität.
        /// </summary>
        public string Name { get; init; }

        /// <summary>
        ///     Shader-Stage des angeforderten Assets.
        /// </summary>
        public ShaderStage Stage { get; init; }

        /// <summary>
        ///     Entry-Point des Shader-Assets.
        /// </summary>
        public string EntryPoint { get; init; }

        public ShaderAsset(
            string      name,
            ShaderStage stage,
            string      entryPoint = "main")
        {
            Name       = name;
            Stage      = stage;
            EntryPoint = entryPoint;
        }
    }
}
