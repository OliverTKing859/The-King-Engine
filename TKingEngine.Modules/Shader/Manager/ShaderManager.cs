using TKingEngine.API.Module.Shader;
using TKingEngine.Modules.Shader.Asset;

namespace TKingEngine.Modules.Shader.Manager
{
    /// <summary>
    ///     Blueprint für zukünftige Runtime-Verantwortungen des Shader-Subsystems.
    /// </summary>
    internal sealed class ShaderManager : IShaderManager
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly Dictionary<string, ShaderData> _shaders = new(StringComparer.OrdinalIgnoreCase);
        private readonly object _sync = new();

        private bool _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // SHADER REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void Register(string path, ShaderData shader)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            ArgumentException.ThrowIfNullOrWhiteSpace(path);

            lock (_sync)
                _shaders[path] = shader;
        }

        public ShaderData? Get(string path)
        {
            lock (_sync)
                return _shaders.TryGetValue(path, out ShaderData shader) ? shader : null;
        }

        public bool Remove(string path)
        {
            lock (_sync)
                return _shaders.Remove(path);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (_isDisposed)
                return;

            lock (_sync)
                _shaders.Clear();

            _isDisposed = true;
        }
    }
}
