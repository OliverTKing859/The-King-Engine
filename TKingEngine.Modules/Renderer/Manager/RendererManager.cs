using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Graphics.Data;

using TKingEngine.Internal.Core.Frame;
using TKingEngine.Modules.Graphics.Manager;

namespace TKingEngine.Modules.Renderer.Manager
{
    /// <summary>
    ///     Adapts engine frame snapshots to the backend-neutral graphics frame contract.
    /// </summary>
    internal sealed class RendererManager : IRendererManager
    {
        private readonly ILogger logger;

        private IGraphicsFrameSink? frameSink;
        private bool isDisposed;

        public RendererManager(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            this.logger = logger;
        }

        public void Attach(IGraphicsFrameSink frameSink)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);
            ArgumentNullException.ThrowIfNull(frameSink);

            if (this.frameSink is not null)
                throw new InvalidOperationException("A graphics frame sink is already attached.");

            this.frameSink = frameSink;
        }

        public void Render(FrameContext frameContext)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            IGraphicsFrameSink sink = frameSink
                ?? throw new InvalidOperationException("The renderer has no graphics frame sink.");

            logger.Trace(
                LogCategory.Render,
                nameof(RendererManager),
                $"Frame | FrameId: {frameContext.FrameId}"
            );

            sink.Render(new GraphicsFrame(
                frameContext.FrameId,
                frameContext.DeltaTime,
                frameContext.Alpha,
                new GraphicsExtent(frameContext.Width, frameContext.Height)
            ));
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            frameSink = null;
            isDisposed = true;

            logger.Info(
                LogCategory.Render,
                nameof(RendererManager),
                "Renderer manager disposed."
            );
        }
    }
}
