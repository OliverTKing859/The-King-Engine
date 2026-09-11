using global::TKingEngine.Graphics.Backend;
using global::TKingEngine.Graphics.Primitives;
using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Stage;
using TKingEngine.Modules.Shader.Binary;

namespace TKingEngine.Modules.Graphics.Binding
{
    /// <summary>
    ///     Transitional composition-time bridge for the current graphics runtime path.
    /// </summary>
    /// <remarks>
    ///     Binds the currently resolved backend together with the shader binary source
    ///     required by the legacy backend initialization flow.
    /// </remarks>
    internal sealed class GraphicsBackendBinding
    {
        private IGraphicsBackend? backend;
        private GraphicsExtent2D initialExtent;
        private IShaderBinarySource? shaderSource;

        public void AttachBackend(IGraphicsBackend backend, GraphicsExtent2D initialExtent)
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

        public GraphicsExtent2D RequireInitialExtent()
            => initialExtent.IsEmpty
                ? throw new InvalidOperationException("A graphics surface must be attached before initialization.")
                : initialExtent;

        public IGraphicsBackend PrepareBackend()
        {
            IGraphicsBackend attachedBackend = backend
                ?? throw new InvalidOperationException("A graphics backend must be attached before initialization.");

            IShaderBinarySource attachedShaderSource = shaderSource
                ?? throw new InvalidOperationException("A shader binary source must be attached before initialization.");

            CompiledShaderArtifact vertexShader = attachedShaderSource.RequireStage(ShaderStage.Vertex);
            CompiledShaderArtifact fragmentShader = attachedShaderSource.RequireStage(ShaderStage.Fragment);

            attachedBackend.SubmitShaders(vertexShader, fragmentShader);
            attachedBackend.AttachShaderResolver(attachedShaderSource.Require);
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
