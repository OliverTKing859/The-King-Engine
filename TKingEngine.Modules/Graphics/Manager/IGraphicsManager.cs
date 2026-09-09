using TKingEngine.Graphics.Legacy;
using TKingEngine.Graphics.Device;

using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Modules.Graphics.Manager
{
    /// <summary>
    ///     Coordinates graphics backend runtime initialization, rendering, resize handling, and disposal.
    /// </summary>
    internal interface IGraphicsManager :
        IInitializable,
        IGraphicsFrameSink,
        IDisposable
    {
        GraphicsDevice? TryGetDevice();
    }
}
