namespace TKingEngine.Graphics.Presentation
{
    /// <summary>
    ///     Represents a backend-neutral GPU presentation surface bound to a native presentation target.
    /// </summary>
    internal abstract class GraphicsSurface : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract PresentationDescription Description { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract void Dispose();
    }
}
