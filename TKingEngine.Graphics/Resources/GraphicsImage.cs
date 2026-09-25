using TKingEngine.Graphics.Device;

namespace TKingEngine.Graphics.Resources
{
    /// <summary>
    ///     Represents a backend-neutral GPU image resource.
    /// </summary>
    internal abstract class GraphicsImage : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract GraphicsDevice          Device     { get; }

        public abstract GraphicsImageDescriptor Descriptor { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract void Dispose();
    }
}
