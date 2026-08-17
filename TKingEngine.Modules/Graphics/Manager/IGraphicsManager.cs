using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Modules.Graphics.Manager
{
    internal interface IGraphicsManager :
        IInitializable,
        IRenderable,
        IDisposable
    { }
}
