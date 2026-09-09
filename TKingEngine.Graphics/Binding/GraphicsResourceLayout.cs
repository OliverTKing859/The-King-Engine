using TKingEngine.Graphics.Device;

namespace TKingEngine.Graphics.Binding
{
    /// <summary>
    ///     Represents a backend-neutral GPU resource layout definition.
    /// </summary>
    internal abstract class GraphicsResourceLayout : IDisposable
    {
        public abstract GraphicsDevice Device { get; }

        public abstract void Dispose();
    }
}
