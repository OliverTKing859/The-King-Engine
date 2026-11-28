using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Presentation;
using TKingEngine.Graphics.Primitives;

using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Graphics.Backend
{
    /// <summary>
    ///     Runtime contract implemented by a concrete graphics backend.
    /// </summary>
    /// <remarks>
    ///     Command recording and presentation are exposed through the graphics device and presenter.
    /// </remarks>
    internal interface IGraphicsBackend : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        string Name { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // BACKEND LIFECYCLE AND COMMAND OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Submits the compiled shader binaries required for pipeline construction.
        ///     Must be called before <see cref="Initialize"/>.
        /// </summary>
        void SubmitShaders(CompiledShaderArtifact vertexShader, CompiledShaderArtifact fragmentShader);

        void AttachShaderResolver(Func<string, ShaderStage, CompiledShaderArtifact> resolver);

        void BindFrameCompletionHandler(Action<ulong> handler);

        void ReleaseResourceBindings();

        void Initialize();

        GraphicsDevice?    TryGetDevice();

        GraphicsPresenter? TryGetPresenter();

        void Resize(GraphicsExtent2D extent);

        /// <summary>
        ///     Enqueues a request to invalidate all cached pipelines that use the shader
        ///     identified by <paramref name="vertexShaderLogicalPath"/>. The invalidation
        ///     is applied safely at the start of the next render frame on the render thread.
        ///     Safe to call from any thread.
        /// </summary>
        void RequestPipelineInvalidation(string vertexShaderLogicalPath);

    }
}
