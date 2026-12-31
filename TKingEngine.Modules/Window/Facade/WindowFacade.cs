using TKingEngine.API.Module.Window;

using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Modules.Window.State;

namespace TKingEngine.Modules.Window.Facade
{
    /// <summary>Game-facing read-only adapter over the engine Window runtime.</summary>
    internal sealed class WindowFacade : IWindow
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly Func<WindowSnapshot> _snapshot;

        // ════════════════════════════════════════════════════════════════════════════════
        // WINDOW STATE
        // ════════════════════════════════════════════════════════════════════════════════
        public Vec2I<int> Size        => _snapshot().Size;
        public WindowMode Mode        => _snapshot().Mode;

        public bool       IsFocused   => _snapshot().IsFocused;
        public bool       IsMinimized => _snapshot().IsMinimized;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        internal WindowFacade(Func<WindowSnapshot> snapshot)
        {
            this._snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
        }
    }
}
