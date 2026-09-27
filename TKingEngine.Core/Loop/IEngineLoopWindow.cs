using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Core.Loop;

/// <summary>Window callbacks required by the engine loop.</summary>
internal interface IEngineLoopWindow
{
    event Action? Loaded;
    event Action<double>? Updated;
    event Action<double>? Rendered;
    event Action? CloseRequested;
    event Action<Vec2I<int>>? Resized;

    Vec2I<int> ClientExtent { get; }
    bool IsMinimized { get; }

    void Close();
    bool TryCenter();
    void ProcessPlatformCommands();
    void PollPlatformInput();
    void Run();
}
