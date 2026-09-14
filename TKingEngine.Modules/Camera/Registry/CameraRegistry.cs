namespace TKingEngine.Modules.Camera.Registry
{
    /// <summary>
    /// Owns the registered camera instances and the currently active camera.
    /// </summary>
    internal sealed class CameraRegistry : IDisposable
    {
        private readonly Dictionary<string, Camera> cameras = new(StringComparer.Ordinal);
        private bool isDisposed;

        public Camera? ActiveCamera { get; private set; }

        public CameraRegistry()
        {
            ActiveCamera = Create("Main");
        }

        public Camera Create(string name)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            if (cameras.TryGetValue(name, out Camera? existing))
                return existing;

            Camera camera = new();
            cameras.Add(name, camera);
            return camera;
        }

        public void SetActive(string name)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);
            ActiveCamera = cameras.TryGetValue(name, out Camera? camera)
                ? camera
                : throw new KeyNotFoundException($"Camera '{name}' is not registered.");
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            ActiveCamera = null;
            cameras.Clear();
            isDisposed = true;
        }
    }
}
