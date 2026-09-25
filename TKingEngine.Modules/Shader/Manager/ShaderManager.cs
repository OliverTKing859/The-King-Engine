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
        private readonly Dictionary<string, ShaderData> shaders = new(StringComparer.OrdinalIgnoreCase);

        private bool isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // SHADER REGISTRATION
        // ════════════════════════════════════════════════════════════════════════════════
        public void Register(string path, ShaderData shader)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);
            ArgumentException.ThrowIfNullOrWhiteSpace(path);

            shaders[path] = shader;
        }

        public ShaderData? Get(string path)
            => shaders.TryGetValue(path, out ShaderData shader) ? shader : null;

        public bool Remove(string path)
            => shaders.Remove(path);

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (isDisposed)
                return;

            shaders.Clear();

            isDisposed = true;
        }
    }
}
