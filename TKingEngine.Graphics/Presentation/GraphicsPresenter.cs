using TKingEngine.Graphics.Commands.Submission;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Primitives;

namespace TKingEngine.Graphics.Presentation
{
    /// <summary>
    ///     Owns the GPU presentation path responsible for presenting submitted graphics work to a surface.
    /// </summary>
    internal abstract class GraphicsPresenter : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract GraphicsDevice   Device  { get; }

        public abstract GraphicsSurface  Surface { get; }

        public abstract GraphicsExtent2D Extent  { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRESENTATION LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public abstract void Resize(GraphicsExtent2D extent);

        public abstract void Present(GraphicsSubmission submission);

        public abstract void Dispose();
    }
}
