using TKingEngine.Graphics.Device;

namespace TKingEngine.Graphics.Pipeline
{
    /// <summary>
    ///     Represents a backend-neutral GPU pipeline object.
    /// </summary>
    internal abstract class GraphicsPipeline : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract GraphicsDevice Device { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // PIPELINE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract void Dispose();
    }
}
