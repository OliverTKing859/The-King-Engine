namespace TKingEngine.Neutral.Graphics.Shader
{
    /// <summary>
    ///     Represents a backend-neutral GPU shader module created from a compiled shader artifact.
    /// </summary>
    public abstract class GraphicsShaderModule : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract void Dispose();
    }
}
