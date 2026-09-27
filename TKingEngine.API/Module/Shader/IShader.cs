namespace TKingEngine.API.Module.Shader
{
    /// <summary>
    ///     Public shader abstraction for the game.
    /// </summary>
    public interface IShader
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // SHADER IDENTIFICATION
        // ════════════════════════════════════════════════════════════════════════════════
        string Path       { get; }

        string EntryPoint { get; }
    }
}
