using TKingEngine.Graphics.Legacy;

namespace TKingEngine.Modules.Graphics.Manager
{
    /// <summary>
    ///     Receives legacy frame snapshots for the current graphics execution path.
    /// </summary>
    internal interface IGraphicsFrameSink
    {
        void Render(GraphicsFrame frame);
    }
}
