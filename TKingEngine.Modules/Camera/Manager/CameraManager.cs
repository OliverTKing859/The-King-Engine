using TKingEngine.Modules.Camera.Registry;
using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Modules.Camera.Manager
{
    /// <summary>
    /// Manages the camera module lifecycle and provides its runtime integration.
    /// </summary>
    internal sealed class CameraManager : IRenderable, IDisposable
    {
        private readonly CameraRegistry registry;
        private bool isDisposed;

        internal Camera? ActiveCamera => registry.ActiveCamera;

        public CameraManager(CameraRegistry registry)
        {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        public void Render(FrameContext frameContext)
        {
            ArgumentNullException.ThrowIfNull(frameContext);

            Camera camera = ActiveCamera
                ?? throw new InvalidOperationException("The camera manager has no active camera.");

            camera.Update(frameContext.DeltaTime);

            if (frameContext.Width > 0 && frameContext.Height > 0)
                camera.SetAspectRatio(frameContext.Width / (float)frameContext.Height);

            frameContext.View = camera.ViewMatrix;
            frameContext.Projection = camera.ProjectionMatrix;
            frameContext.ViewProjection = camera.ViewProjectionMatrix;
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            registry.Dispose();
            isDisposed = true;
        }
    }
}
