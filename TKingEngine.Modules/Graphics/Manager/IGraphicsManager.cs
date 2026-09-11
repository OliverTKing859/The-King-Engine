using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Commands;
using TKingEngine.Graphics.Presentation;
using TKingEngine.Graphics.Primitives;

using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Modules.Graphics.Manager
{
    /// <summary>
    ///     Coordinates graphics backend runtime initialization, rendering, resize handling, and disposal.
    /// </summary>
    internal interface IGraphicsManager :
        IInitializable,
        IDisposable
    {
        GraphicsDevice? TryGetDevice();

        GraphicsPresenter? TryGetPresenter();

        GraphicsCommandEncoder CreateCommandEncoder();

        void Submit(GraphicsSubmission submission);

        void ReleaseResourceBindings();

        void Resize(GraphicsExtent2D extent);
    }
}
