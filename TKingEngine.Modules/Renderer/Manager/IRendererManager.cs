using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Modules.Graphics.Manager;

namespace TKingEngine.Modules.Renderer.Manager
{
    /// <summary>
    ///     Connects the engine render cycle to a neutral graphics frame sink.
    /// </summary>
    internal interface IRendererManager : IRenderable, IDisposable
    {
        void Attach(IGraphicsFrameSink frameSink);
    }
}
