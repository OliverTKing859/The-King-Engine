using TKingEngine.Abstractions.Core.Math;

namespace TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Window
{
    public interface IWindowHost
    {
        bool IsOpen { get; }

        void Run();
        void Close();
        void Center();

        event Action? Loaded;
        event Action<double>? Updated;
        event Action<double>? Rendered;
        event Action? OnClose;
        event Action<Vec2D<int>>? OnResize;
    }
}
