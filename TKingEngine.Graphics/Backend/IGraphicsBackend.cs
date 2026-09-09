using TKingEngine.Graphics.Legacy;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Presentation;
using TKingEngine.Graphics.Primitives;
using TKingEngine.Internal.Shader.Artifacts;

namespace TKingEngine.Graphics.Backend
{
    /// <summary>
    ///     Legacy runtime contract implemented by a concrete graphics backend.
    /// </summary>
    /// <remarks>
    ///     This interface preserves the current runtime path during the migration.
    ///     It is not the final long-term model for engine-defined GPU capabilities.
    ///     The current <see cref="RenderFrame"/> and <see cref="Resize"/> members remain as legacy
    ///     compatibility seams until the command, presentation, and renderer migration phases are completed.
    ///     The frame payload intentionally lives in <c>TKingEngine.Graphics.Legacy</c> rather than a shared data bucket.
    /// </remarks>
    internal interface IGraphicsBackend : IDisposable
    {
        string Name { get; }

        /// <summary>
        ///     Submits the compiled shader binaries required for pipeline construction.
        ///     Must be called before <see cref="Initialize"/>.
        /// </summary>
        void SubmitShaders(CompiledShaderArtifact vertexShader, CompiledShaderArtifact fragmentShader);

        void Initialize();

        GraphicsDevice? TryGetDevice();

        GraphicsPresenter? TryGetPresenter();

        void RenderFrame(GraphicsFrame frame);

        void Resize(GraphicsExtent2D extent);
    }
}
