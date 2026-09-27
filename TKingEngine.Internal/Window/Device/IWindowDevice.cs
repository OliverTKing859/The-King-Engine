using TKingEngine.Internal.Window.Context.Handle;
using TKingEngine.Internal.Window.Context.InputContext;

using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Internal.Window.Device
{
    /// <summary>Technical window resource contract implemented by Infrastructure.</summary>
    internal interface IWindowDevice : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // WINDOW STATE
        // ════════════════════════════════════════════════════════════════════════════════
        Vec2I<int> Position     { get; }
        Vec2I<int> ClientExtent { get; }
        bool IsResizable        { get; }
        bool IsOpen             { get; }
        bool IsCloseRequested   { get; }
        bool IsLoopExited       { get; }
        bool IsDisposed         { get; }
        bool IsFocused          { get; }
        bool IsMinimized        { get; }
        bool HasPendingResize   { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // WINDOW EVENTS
        // ════════════════════════════════════════════════════════════════════════════════
        event Action?             Loaded;
        event Action<double>?     Updated;
        event Action<double>?     Rendered;
        event Action?             CloseRequested;
        event Action?             LoopExited;
        event Action<Vec2I<int>>? Resized;
        event Action<bool>?       FocusChanged;

        // ════════════════════════════════════════════════════════════════════════════════
        // WINDOW OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        void Close();
        void Run();
        void SetTitle(string title);
        void SetDecorated(bool decorated);
        void SetFullscreen(bool fullscreen);
        void SetResizable(bool resizable);
        void SetMonitorBounds();
        void RestoreWindowedSize(Vec2I<int> size);
        void RestoreWindowedBounds(Vec2I<int> position, Vec2I<int> size);
        bool TryCenter();
        INativeWindowHandle GetNativeHandle();
        IWindowInputContext GetInput();
    }
}
