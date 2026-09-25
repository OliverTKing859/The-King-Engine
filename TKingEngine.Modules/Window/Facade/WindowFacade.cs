using TKingEngine.API.Module.Window;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Window.Facade
{
    /// <summary>Game-facing read-only adapter over the engine Window runtime.</summary>
    internal sealed class WindowFacade : IWindow
    {
        private readonly Func<Vec2I<int>> size;
        private readonly Func<WindowMode> mode;
        private readonly Func<bool> isFocused;
        private readonly Func<bool> isMinimized;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        internal WindowFacade(
            Func<Vec2I<int>> size,
            Func<WindowMode> mode,
            Func<bool>       isFocused,
            Func<bool>       isMinimized)
        {
            this.size        = size        ?? throw new ArgumentNullException(nameof(size));
            this.mode        = mode        ?? throw new ArgumentNullException(nameof(mode));
            this.isFocused   = isFocused   ?? throw new ArgumentNullException(nameof(isFocused));
            this.isMinimized = isMinimized ?? throw new ArgumentNullException(nameof(isMinimized));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WINDOW STATE
        // ════════════════════════════════════════════════════════════════════════════════
        public Vec2I<int> Size        => size();
        public WindowMode Mode        => mode();

        public bool       IsFocused   => isFocused();
        public bool       IsMinimized => isMinimized();
    }
}
