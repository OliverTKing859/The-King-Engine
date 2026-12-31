namespace TKingEngine.Modules.Camera.Registry
{
    /// <summary>
    /// Owns the registered camera instances and the currently active camera.
    /// </summary>
    internal sealed class CameraRegistry : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly Dictionary<string, Camera> _cameras = new(StringComparer.Ordinal);
        private          bool                       _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public Camera? ActiveCamera { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public CameraRegistry()
        {
            ActiveCamera = Create("Main");
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CAMERA REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        public Camera Create(string name)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            if (_cameras.TryGetValue(name, out Camera? existing))
                return existing;

            Camera camera = new();

            _cameras.Add(name, camera);

            return camera;
        }

        public void SetActive(string name)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            ActiveCamera = _cameras.TryGetValue(name, out Camera? camera)
                ? camera
                : throw new KeyNotFoundException(
                    $"Camera '{name}' is not registered."
                    );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (_isDisposed)
                return;

            ActiveCamera = null;

            _cameras.Clear();

            _isDisposed   = true;
        }
    }
}
