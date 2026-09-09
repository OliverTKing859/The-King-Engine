using TKingEngine.Graphics.Device;

namespace TKingEngine.Graphics.Pipeline
{
    /// <summary>
    ///     Represents a backend-neutral GPU pipeline object.
    /// </summary>
    internal abstract class GraphicsPipeline : IDisposable
    {
        public abstract GraphicsDevice Device { get; }

        public abstract void Dispose();
    }
}
