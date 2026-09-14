using TKingEngine.Modules.Camera.Registry;

namespace TKingEngine.Modules.Camera
{
    /// <summary>
    /// Manages the camera module lifecycle and provides its runtime integration.
    /// </summary>
    internal sealed class CameraManager : IDisposable
    {
        private readonly CameraRegistry registry;
        private bool isDisposed;

        public CameraRuntime Runtime { get; }

        internal Camera? ActiveCamera => registry.ActiveCamera;

        public CameraManager(CameraRegistry registry)
        {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
            Runtime = new CameraRuntime(this);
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
