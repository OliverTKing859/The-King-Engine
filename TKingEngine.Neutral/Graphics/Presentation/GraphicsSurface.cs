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
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract void Dispose();
    }
}
