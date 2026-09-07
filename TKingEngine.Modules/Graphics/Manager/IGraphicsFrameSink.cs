using TKingEngine.Graphics.Data;

namespace TKingEngine.Modules.Graphics.Manager
{
    /// <summary>
    ///     Receives backend-neutral frame snapshots for graphics execution.
    /// </summary>
    internal interface IGraphicsFrameSink
    {
        void Render(GraphicsFrame frame);
    }
}
