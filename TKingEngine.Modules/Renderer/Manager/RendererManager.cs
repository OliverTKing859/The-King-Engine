using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Core.Frame;
using TKingEngine.Modules.Graphics.Manager;
using TKingEngine.Modules.Renderer;
using TKingEngine.Graphics.Commands;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;

namespace TKingEngine.Modules.Renderer.Manager
{
    /// <summary>
    ///     Temporary render-loop adapter for the current graphics runtime path.
    /// </summary>
    /// <remarks>
    ///     Projects engine frame snapshots into the existing graphics frame contract.
    ///     This type is not the long-term renderer architecture and retains the legacy frame bridge only until command submission replaces it.
    /// </remarks>
    internal sealed class RendererManager : IRendererManager
    {
        private readonly ILogger logger;

        private IGraphicsManager? graphics;
        private readonly RenderQueue queue = new();
        private bool isDisposed;

        public RendererManager(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            this.logger = logger;
        }

        public void Attach(IGraphicsManager graphics)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);
            ArgumentNullException.ThrowIfNull(graphics);

            if (this.graphics is not null)
                throw new InvalidOperationException("Graphics is already attached to the renderer.");

            this.graphics = graphics;
        }

        public void Enqueue(IMesh mesh, IMaterial material) => queue.Enqueue(mesh, material);

        public void Render(FrameContext frameContext)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);

            IGraphicsManager graphics = this.graphics
                ?? throw new InvalidOperationException("The renderer has no graphics manager.");
            var presenter = graphics.TryGetPresenter()
                ?? throw new InvalidOperationException("The renderer has no graphics presenter.");

            using GraphicsCommandEncoder commands = graphics.CreateCommandEncoder();
            using GraphicsRenderEncoder render = commands.BeginRender(presenter);
            RenderPassContext pass = new(frameContext, presenter, commands, render);

            foreach (RenderObject renderObject in queue.Objects)
            {
                pass.Render.Draw(new GraphicsDrawCommand(
                    (uint)renderObject.Mesh.VertexData.Length,
                    (uint)renderObject.Mesh.IndexData.Length,
                    null));
            }

            render.Dispose();
            graphics.Submit(commands.Finish());
            queue.Clear();
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            queue.Clear();
            graphics = null;
            isDisposed = true;

            logger.Info(
                LogCategory.Render,
                nameof(RendererManager),
                "Renderer manager disposed."
            );
        }
    }
}
