using TKingEngine.Abstractions.Engine.Math;

namespace TKingEngine.Abstractions.Engine.Core.Window
{
    public interface IWindow
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        Vec2D<int> Size { get; }
        bool IsOpen { get; }

        event Action? Loaded;
        event Action<double>? Updated;
        event Action<double>? Rendered;
        event Action? OnClose;
        event Action<Vec2D<int>>? OnResize;

        void Run();

        void Close();

        void Center();
    }
}