using global::TKingEngine.Graphics.Backend;
using global::TKingEngine.Graphics.Data;
using TKingEngine.Modules.Shader.Binary;
using GraphicsShaderStage = global::TKingEngine.Graphics.Data.ShaderStage;

namespace TKingEngine.Modules.Graphics.Binding
{
    /// <summary>
    ///     Owns the composition-time binding of the active graphics backend and the shader binaries required for backend initialization.
    /// </summary>
    internal sealed class GraphicsBackendBinding
    {
        private IGraphicsBackend? backend;
        private GraphicsExtent initialExtent;
        private IShaderBinarySource? shaderSource;

        public void AttachBackend(IGraphicsBackend backend, GraphicsExtent initialExtent)
        {
            ArgumentNullException.ThrowIfNull(backend);

            if (this.backend is not null)
                throw new InvalidOperationException("A graphics backend is already attached.");

            if (initialExtent.IsEmpty)
                throw new ArgumentException("The initial graphics surface extent cannot be empty.", nameof(initialExtent));

            this.backend = backend;
            this.initialExtent = initialExtent;
        }

        public void AttachShaderSource(IShaderBinarySource shaderSource)
        {
            ArgumentNullException.ThrowIfNull(shaderSource);
            this.shaderSource = shaderSource;
        }

        public GraphicsExtent RequireInitialExtent()
            => initialExtent.IsEmpty
                ? throw new InvalidOperationException("A graphics surface must be attached before initialization.")
                : initialExtent;

        public IGraphicsBackend PrepareBackend()
        {
            IGraphicsBackend attachedBackend = backend
                ?? throw new InvalidOperationException("A graphics backend must be attached before initialization.");

            IShaderBinarySource attachedShaderSource = shaderSource
                ?? throw new InvalidOperationException("A shader binary source must be attached before initialization.");

            ShaderBinary vertexShader = attachedShaderSource.RequireStage(GraphicsShaderStage.Vertex);
            ShaderBinary fragmentShader = attachedShaderSource.RequireStage(GraphicsShaderStage.Fragment);

            attachedBackend.SubmitShaders(vertexShader, fragmentShader);
            return attachedBackend;
        }

        public void Reset()
        {
            backend = null;
            initialExtent = default;
            shaderSource = null;
        }
    }
}
