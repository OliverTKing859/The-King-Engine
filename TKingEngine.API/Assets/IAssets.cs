using TKingEngine.API.Module.Shader;

namespace TKingEngine.API.Assets
{
    /// <summary>
    ///     Bündelt die game-seitig verfügbaren Asset-Fähigkeiten.
    /// </summary>
    public interface IAssets
    {
        /// <summary>
        ///     Bietet Zugriff auf Shader-Assets.
        /// </summary>
        IShader Shader { get; }
    }
}
