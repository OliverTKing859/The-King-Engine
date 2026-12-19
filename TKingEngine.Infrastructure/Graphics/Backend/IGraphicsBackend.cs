using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Presentation;
using TKingEngine.Neutral.Graphics.Primitives;

using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Stage;
using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Infrastructure.Graphics.Backend
{
    /// <summary>Runtime contract implemented by a concrete graphics backend.</summary>
    public interface IGraphicsBackend : IDisposable
    {
        string Name { get; }
        void SubmitShaders(CompiledShaderArtifact vertexShader, CompiledShaderArtifact fragmentShader);
        void AttachShaderResolver(Func<string, ShaderStage, CompiledShaderArtifact> resolver);
        void AttachArtifactResolver(Func<ShaderArtifactId, CompiledShaderArtifact> resolver);
        void BindFrameCompletionHandler(Action<ulong> handler);
        void ReleaseResourceBindings();
        void Initialize();
        GraphicsDevice? TryGetDevice();
        GraphicsPresenter? TryGetPresenter();
        void Resize(GraphicsExtent2D extent);
        void RequestPipelineInvalidation(string vertexShaderLogicalPath);
    }
}
