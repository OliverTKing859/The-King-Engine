using TKingEngine.API.Module.Window;
using TKingEngine.Mathematics.Albredo.Vector2;
using TKingEngine.Modules.Window.State;

namespace TKingEngine.Modules.Window.Facade
{
    /// <summary>Game-facing read-only adapter over the engine Window runtime.</summary>
    internal sealed class WindowFacade : IWindow
    {
        private readonly Func<WindowSnapshot> snapshot;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        internal WindowFacade(Func<WindowSnapshot> snapshot)
        {
            this.snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WINDOW STATE
        // ════════════════════════════════════════════════════════════════════════════════
        public Vec2I<int> Size        => snapshot().Size;
        public WindowMode Mode        => snapshot().Mode;

        public bool       IsFocused   => snapshot().IsFocused;
        public bool       IsMinimized => snapshot().IsMinimized;
    }
}
