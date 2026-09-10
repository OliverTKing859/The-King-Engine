namespace TKingEngine.API.Module.Shader
{
    /// <summary>
    ///     Öffentliche Shader-Abstraktion für das Game.
    /// </summary>
    public interface IShader
    {
        string Path { get; }

        string EntryPoint { get; }
    }
}
