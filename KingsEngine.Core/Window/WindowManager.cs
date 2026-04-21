using TKingEngine.Abstractions.Engine.Core.Window;
using TKingEngine.Abstractions.Engine.Math;

namespace TKingEngine.Core.Window
{
    public sealed class WindowManager
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly IWindow window;


        public void Run() => window.Run();

        public void Close() => window.Close();

        public void Center() => window.Center();

        public bool IsOpen => window.IsOpen;
        public Vec2D<int> Size => window.Size;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public WindowManager(IWindow window)
        {
            this.window = window;
        }

        // ════════════════════════════════════════════════════════════
        // EVENTS
        // ════════════════════════════════════════════════════════════
        public event Action? Loaded
        {
            add => window.Loaded += value;
            remove => window.Loaded -= value;
        }

        public event Action<double>? Updated
        {
            add => window.Updated += value;
            remove => window.Updated -= value;
        }

        public event Action<double>? Rendered
        {
            add => window.Rendered += value;
            remove => window.Rendered -= value;
        }

        public event Action? OnClose
        {
            add => window.OnClose += value;
            remove => window.OnClose -= value;
        }

        public event Action<Vec2D<int>>? OnResize
        {
            add => window.OnResize += value;
            remove => window.OnResize -= value;
        }
    }
}