using TKingEngine.Graphics.Device;

namespace TKingEngine.Graphics.Resources
{
    /// <summary>
    ///     Represents a backend-neutral GPU shader module created from a compiled shader artifact.
    /// </summary>
    internal abstract class GraphicsShaderModule : IDisposable
    {
        public abstract GraphicsDevice Device { get; }

        public abstract void Dispose();
    }
}
