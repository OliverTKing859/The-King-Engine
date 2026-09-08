using TKingEngine.API.Module.Shader.Stage;

namespace TKingEngine.API.Module.Shader
{
    /// <summary>
    ///     Öffentlicher Shader-Asset-Zugriff für das Game.
    /// </summary>
    public interface IShader
    {
        /// <summary>
        ///     Lädt ein Shader-Asset über logischen Namen und Stage.
        /// </summary>
        ShaderAsset LoadShader(
            string      name,
            ShaderStage stage,
            string      entryPoint = "main"
        );
    }
}
