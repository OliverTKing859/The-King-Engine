using TKingEngine.API.Module.Window;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Window.Facade
{
    /// <summary>Game-facing read-only adapter over the engine Window runtime.</summary>
    internal sealed class WindowFacade : IWindow
    {
        private readonly Func<Vec2I<int>> size;
        private readonly Func<WindowMode> mode;

        internal WindowFacade(Func<Vec2I<int>> size, Func<WindowMode> mode)
        {
            this.size = size ?? throw new ArgumentNullException(nameof(size));
            this.mode = mode ?? throw new ArgumentNullException(nameof(mode));
        }

        public Vec2I<int> Size => size();
        public WindowMode Mode => mode();
    }
}
