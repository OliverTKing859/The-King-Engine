namespace TKingEngine.Neutral.Graphics.Presentation
{
    /// <summary>
    ///     Represents a backend-neutral GPU presentation surface bound to a native presentation target.
    /// </summary>
    public abstract class GraphicsSurface : IDisposable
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
