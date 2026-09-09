using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Presentation;

namespace TKingEngine.Graphics.Commands
{
    /// <summary>
    ///     Encodes backend-neutral GPU command streams for later submission and presentation.
    /// </summary>
    internal abstract class GraphicsCommandEncoder : IDisposable
    {
        public abstract GraphicsDevice Device { get; }

        public abstract GraphicsRenderEncoder BeginRender(GraphicsPresenter presenter);

        public abstract GraphicsSubmission Finish();

        public abstract void Dispose();
    }
}
