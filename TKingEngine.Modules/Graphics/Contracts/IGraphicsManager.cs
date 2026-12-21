using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Presentation;
using TKingEngine.Neutral.Graphics.Primitives;

using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Composition;

using TKingEngine.Neutral.Graphics.Commands.Encoder;
using TKingEngine.Neutral.Graphics.Commands.Submission;

namespace TKingEngine.Modules.Graphics.Contracts
{
    /// <summary>
    ///     Coordinates graphics backend runtime initialization, rendering, resize handling, and disposal.
    /// </summary>
    [ModuleContractPolicy("Graphics", "Renderer", "Composition")]
    internal interface IGraphicsManager :
        IInitializable,
        IDisposable
    {
        bool RequiresRenderDisposal { get; }

        void BindThreadingContext(IEngineThreadingContext threading);

        void BindFrameCompletionHandler(Action<ulong> handler);

        GraphicsDevice? TryGetDevice();

        GraphicsPresenter? TryGetPresenter();

        GraphicsCommandEncoder CreateCommandEncoder();

        void Submit(GraphicsSubmission submission);


        void ReleaseResourceBindings();

        void Resize(GraphicsExtent2D extent);

        /// <summary>
        ///     Enqueues a request to invalidate all cached pipelines that reference
        ///     <paramref name="vertexShaderLogicalPath"/>. Applied at the start of the
        ///     next render frame on the render thread. Safe to call from any thread.
        /// </summary>
        void RequestPipelineInvalidation(string vertexShaderLogicalPath);
    }
}
