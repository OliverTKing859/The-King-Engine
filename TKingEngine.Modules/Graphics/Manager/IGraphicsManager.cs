using TKingEngine.Graphics.Data;

using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Modules.Graphics.Manager
{
    /// <summary>
    ///     Coordinates graphics backend configuration, initialization, and lifetime.
    /// </summary>
    internal interface IGraphicsManager :
        IInitializable,
        IGraphicsFrameSink,
        IDisposable
    {
        string BackendName { get; }

        bool IsInitialized { get; }

        void AttachSurface(GraphicsSurfaceInfo surface);
    }
}
