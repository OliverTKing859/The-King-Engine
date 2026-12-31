using TKingEngine.API.Module.Window;

using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Window.State
{
    /// <summary>Engine-owned runtime data that is intentionally absent from the public API.</summary>
    internal sealed class WindowRuntimeState
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public Vec2I<int> Position { get; private set; }
        public Vec2I<int> Size { get; private set; }
        public WindowMode Mode { get; private set; }
        public bool Resizable { get; private set; }
        public WindowState Lifecycle { get; private set; } = WindowState.Created;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowRuntimeState(Vec2I<int> size, WindowMode mode)
        {
            Position  = new Vec2I<int>(0, 0);
            Size      = size;
            Mode      = mode;
            Resizable = true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // STATE UPDATES
        // ════════════════════════════════════════════════════════════════════════════════
        internal void MarkReady() => Lifecycle = WindowState.Ready;

        internal void MarkActive() => Lifecycle = WindowState.Active;

        internal void MarkClosing() => Lifecycle = WindowState.Closing;

        internal void MarkClosed() => Lifecycle = WindowState.Closed;

        internal void UpdatePresentation(Vec2I<int> size, WindowMode mode)
        {
            Size = size;
            Mode = mode;
        }

        internal void UpdatePresentation(
            Vec2I<int> position,
            Vec2I<int> size,
            WindowMode mode,
            bool       resizable
            )
        {
            Position = position;
            Size = size;
            Mode = mode;
            Resizable = resizable;
        }
    }
}
