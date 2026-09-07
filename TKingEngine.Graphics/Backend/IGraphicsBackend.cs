using TKingEngine.Graphics.Data;

namespace TKingEngine.Graphics.Backend
{
    /// <summary>
    ///     Contract implemented by a concrete graphics API backend.
    /// </summary>
    internal interface IGraphicsBackend : IDisposable
    {
        string Name { get; }

        void Initialize();

        void RenderFrame(GraphicsFrame frame);

        void Resize(GraphicsExtent extent);
    }
}
