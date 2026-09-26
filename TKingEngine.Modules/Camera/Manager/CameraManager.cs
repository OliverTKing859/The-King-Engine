using TKingEngine.Modules.Camera.Registry;

using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Modules.Camera.Manager
{
    /// <summary>
    /// Manages the camera module lifecycle and provides its runtime integration.
    /// </summary>
    internal sealed class CameraManager : IGameFramePreparable, IDisposable
    {
        private readonly CameraRegistry registry;
        private IEngineThreadingContext? threading;
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        internal Camera? ActiveCamera
        {
            get
            {
                threading?.RequireRole(ThreadRole.Game);
                return registry.ActiveCamera;
            }
        }

        internal void BindThreadingContext(IEngineThreadingContext threading)
        {
            ArgumentNullException.ThrowIfNull(threading);
            this.threading = threading;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public CameraManager(CameraRegistry registry)
        {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // GAME-OWNED FRAME PREPARATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void PrepareFrame(FrameContext frameContext)
        {
            threading?.RequireRole(ThreadRole.Game);
            ArgumentNullException.ThrowIfNull(frameContext);

            Camera camera = ActiveCamera
                ?? throw new InvalidOperationException("The camera manager has no active camera.");

            camera.Update(frameContext.DeltaTime);

            if (frameContext.Width > 0 && frameContext.Height > 0)
                camera.SetAspectRatio(frameContext.Width / (float)frameContext.Height);

            frameContext.View           = camera.ViewMatrix;
            frameContext.Projection     = camera.ProjectionMatrix;
            frameContext.ViewProjection = camera.ViewProjectionMatrix;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (isDisposed)
                return;

            registry.Dispose();

            isDisposed = true;
        }
    }
}
