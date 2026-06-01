using TKingEngine.Abstractions.Engine.Core.Lifecycle;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Modules.Graphic.Render
{
    /// <summary>
    /// 
    /// </summary>
    public sealed class RenderManager : IInitializable, IRenderable, IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ 
        private readonly IRendererBackend backend;

        // ═══ Engine logger
        private readonly ILogger logger;
        // ═══
        private const string LogCategory = "RENDER:Manager";

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// 
        /// </summary>
        /// <param name="backend"></param>
        /// <param name="logger"></param>
        public RenderManager(IRendererBackend backend, ILogger logger)
        {
            this.backend = backend;
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // INITIALIZABLE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Initialize()
        {
            logger.Info(
                LogCategory,
                "RenderManager is being initialized"
            );

            backend.Initialize();

            logger.Info(
                LogCategory,
                "RenderManager ready"
            );
        }

        // ════════════════════════════════════════════════════════════
        // RENDERABLE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Render(double alpha)
        {
            logger.Debug("RENDER", "Frame");

            backend.RenderFrame();
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSABLE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            logger.Info(
                LogCategory,
                "RenderManager disposed."
            );

            backend.Dispose();
        }
    }
}
