using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Binary;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Infrastructure.Graphics.Backend;

using TKingEngine.Neutral.Graphics.Primitives;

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
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private IGraphicsBackend?    _backend;
        private GraphicsExtent2D     _initialExtent;
        private IShaderBinarySource? _shaderSource;

        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND BINDING
        // ════════════════════════════════════════════════════════════════════════════════
        public void AttachBackend(IGraphicsBackend backend, GraphicsExtent2D initialExtent)
        {
            ArgumentNullException.ThrowIfNull(backend);

            if (this._backend is not null)
                throw new InvalidOperationException(
                    "A graphics backend is already attached."
                    );

            if (initialExtent.IsEmpty)
                throw new ArgumentException(
                    "The initial graphics surface extent cannot be empty.",
                    nameof(initialExtent)
                    );

            this._backend = backend;
            this._initialExtent = initialExtent;
        }

        public void AttachShaderSource(IShaderBinarySource shaderSource)
        {
            ArgumentNullException.ThrowIfNull(shaderSource);
            this._shaderSource = shaderSource;
        }

        public GraphicsExtent2D RequireInitialExtent()
            => _initialExtent.IsEmpty
                ? throw new InvalidOperationException(
                    "A graphics surface must be attached before initialization."
                    )
                : _initialExtent;

        public IGraphicsBackend PrepareBackend()
        {
            IGraphicsBackend attachedBackend = _backend
                ?? throw new InvalidOperationException(
                    "A graphics backend must be attached before initialization."
                    );

            IShaderBinarySource attachedShaderSource = _shaderSource
                ?? throw new InvalidOperationException(
                    "A shader binary source must be attached before initialization."
                    );

            CompiledShaderArtifact vertexShader = attachedShaderSource.RequireStage(ShaderStage.Vertex);
            CompiledShaderArtifact fragmentShader = attachedShaderSource.RequireStage(ShaderStage.Fragment);

            attachedBackend.SubmitShaders(vertexShader, fragmentShader);
            attachedBackend.AttachShaderResolver(attachedShaderSource.Require);
            attachedBackend.AttachArtifactResolver(id =>
                attachedShaderSource.TryGetArtifact(id, out CompiledShaderArtifact artifact)
                    ? artifact
                    : throw new InvalidOperationException(
                        $"Shader artifact '{id}' is not available."
                        )
            );

            return attachedBackend;
        }

        public void Reset()
        {
            _backend = null;
            _initialExtent = default;
            _shaderSource = null;
        }
    }
}
