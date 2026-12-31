using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Window.State
{
    /// <summary>Engine-owned reversible windowed baseline for future transitions.</summary>
    /// <remarks>
    ///     This contains neutral logical windowed state. Native styles, monitor handles
    ///     and platform snapshots belong to infrastructure adapters.
    /// </remarks>
    internal sealed class WindowBaseline
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public Vec2I<int> Position { get; private set; }
        public Vec2I<int> Size { get; private set; }
        public bool Resizable { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowBaseline(Vec2I<int> size)
        {
            Position  = new Vec2I<int>(0, 0);
            Size      = size;
            Resizable = true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // BASELINE CAPTURE
        // ════════════════════════════════════════════════════════════════════════════════
        internal void Capture(Vec2I<int> size) => Size = size;

        internal void Capture(
            Vec2I<int> position,
            Vec2I<int> size,
            bool       resizable
            )
        {
            Position = position;
            Size = size;
            Resizable = resizable;
        }
    }
}
