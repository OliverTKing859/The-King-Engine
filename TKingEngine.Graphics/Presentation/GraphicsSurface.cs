namespace TKingEngine.Graphics.Presentation
{
    /// <summary>
    ///     Represents a backend-neutral GPU presentation surface bound to a native presentation target.
    /// </summary>
    internal abstract class GraphicsSurface : IDisposable
    {
        public abstract PresentationDescription Description { get; }

        public abstract void Dispose();
    }
}
