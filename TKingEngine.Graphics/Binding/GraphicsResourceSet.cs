using TKingEngine.Graphics.Device;

namespace TKingEngine.Graphics.Binding
{
    /// <summary>
    ///     Represents a backend-neutral bound GPU resource set.
    /// </summary>
    internal abstract class GraphicsResourceSet : IDisposable
    {
        public abstract GraphicsDevice Device { get; }

        public abstract GraphicsResourceLayout Layout { get; }

        public abstract void Dispose();
    }
}
