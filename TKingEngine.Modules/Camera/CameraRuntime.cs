using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Modules.Camera
{
    /// <summary>
    /// Publishes the active camera's neutral matrices into the current render frame.
    /// </summary>
    internal sealed class CameraRuntime : IRenderable
    {
        private readonly CameraManager manager;

        public CameraRuntime(CameraManager manager)
        {
            this.manager = manager ?? throw new ArgumentNullException(nameof(manager));
        }

        public void Render(FrameContext frameContext)
        {
            ArgumentNullException.ThrowIfNull(frameContext);

            Camera camera = manager.ActiveCamera
                ?? throw new InvalidOperationException("The camera manager has no active camera.");

            if (frameContext.Width > 0 && frameContext.Height > 0)
                camera.SetAspectRatio(frameContext.Width / (float)frameContext.Height);

            frameContext.View = camera.ViewMatrix;
            frameContext.Projection = camera.ProjectionMatrix;
            frameContext.ViewProjection = camera.ViewProjectionMatrix;
        }
    }
}
