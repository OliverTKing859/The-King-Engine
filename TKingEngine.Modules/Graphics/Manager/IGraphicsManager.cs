using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Presentation;
using TKingEngine.Graphics.Primitives;

using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Graphics.Commands.Encoder;
using TKingEngine.Graphics.Commands.Submission;

namespace TKingEngine.Modules.Graphics.Manager
{
    /// <summary>
    ///     Coordinates graphics backend runtime initialization, rendering, resize handling, and disposal.
    /// </summary>
    internal interface IGraphicsManager :
        IInitializable,
        IDisposable
    {
        void BindThreadingContext(IEngineThreadingContext threading);

        void BindFrameCompletionHandler(Action<ulong> handler);

        GraphicsDevice? TryGetDevice();

        GraphicsPresenter? TryGetPresenter();

        GraphicsCommandEncoder CreateCommandEncoder();

        void Submit(GraphicsSubmission submission);


        void ReleaseResourceBindings();

        void Resize(GraphicsExtent2D extent);
    }
}
