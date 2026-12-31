using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Threading;

using TKingEngine.Modules.Camera.Registry;

namespace TKingEngine.Modules.Camera.Manager
{
    /// <summary>
    /// Manages the camera module lifecycle and provides its runtime integration.
    /// </summary>
    internal sealed class CameraManager : IGameFramePreparable, IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly CameraRegistry       _registry;
        private IEngineThreadingContext?      _threading;
        private bool                          _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        internal Camera? ActiveCamera
        {
            get
            {
                _threading?.RequireRole(ThreadRole.Game);

                return _registry.ActiveCamera;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public CameraManager(CameraRegistry registry)
        {
            this._registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // THREADING CONTEXT BINDING
        // ════════════════════════════════════════════════════════════════════════════════
        internal void BindThreadingContext(IEngineThreadingContext threading)
        {
            ArgumentNullException.ThrowIfNull(threading);
            this._threading = threading;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // GAME-OWNED FRAME PREPARATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void PrepareFrame(FrameContext frameContext)
        {
            _threading?.RequireRole(ThreadRole.Game);
            ArgumentNullException.ThrowIfNull(frameContext);

            Camera camera = ActiveCamera
                ?? throw new InvalidOperationException(
                    "The camera manager has no active camera."
                    );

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
            if (_isDisposed)
                return;

            _registry.Dispose();

            _isDisposed = true;
        }
    }
}
