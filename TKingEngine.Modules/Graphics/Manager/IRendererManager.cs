using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Modules.Graphics.Manager
{
    /// <summary>
    ///     Connects the engine render cycle to a neutral graphics frame sink.
    /// </summary>
    internal interface IRendererManager : IRenderable, IDisposable
    {
        void Attach(IGraphicsFrameSink frameSink);
    }
}
