namespace TKingEngine.Neutral.Graphics.Image
{
    /// <summary>
    ///     Represents a backend-neutral GPU image resource.
    /// </summary>
    /// <remarks>
    ///     An image always belongs to the <c>GraphicsDevice</c> that created it. That association
    ///     is established by the creating device and is not part of the resource contract: backends
    ///     identify compatible resources by their concrete backend type, not by an exposed device.
    /// </remarks>
    public abstract class GraphicsImage : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract GraphicsImageDescriptor Descriptor { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract void Dispose();
    }
}
