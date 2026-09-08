using TKingEngine.Graphics.Data;
using TKingEngine.Internal.Graphics.Shader;

namespace TKingEngine.Graphics.Backend
{
    /// <summary>
    ///     Contract implemented by a concrete graphics API backend.
    /// </summary>
    internal interface IGraphicsBackend : IDisposable
    {
        string Name { get; }

        /// <summary>
        ///     Submits the compiled shader binaries required for pipeline construction.
        ///     Must be called before <see cref="Initialize"/>.
        /// </summary>
        void SubmitShaders(ShaderBinary vertexShader, ShaderBinary fragmentShader);

        void Initialize();

        void RenderFrame(GraphicsFrame frame);

        void Resize(GraphicsExtent extent);
    }
}
