using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Window.State
{
    /// <summary>Engine-owned reversible windowed baseline for future transitions.</summary>
    /// <remarks>
    ///     This intentionally contains only neutral logical geometry. Native styles,
    ///     monitor handles and platform snapshots belong to infrastructure adapters.
    /// </remarks>
    internal sealed class WindowBaseline
    {
        public Vec2I<int> Size { get; private set; }

        public WindowBaseline(Vec2I<int> size)
        {
            Size = size;
        }

        internal void Capture(Vec2I<int> size) => Size = size;
    }
}
