namespace TKingEngine.Graphics.Shader
{
    /// <summary>
    ///     Represents a backend-neutral GPU shader module created from a compiled shader artifact.
    /// </summary>
    internal abstract class GraphicsShaderModule : IDisposable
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
