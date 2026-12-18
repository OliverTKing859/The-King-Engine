using TKingEngine.API.Core.Game;
using TKingEngine.API.Module.Cursor.Modes;
using TKingEngine.API.Module.Window;
using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Context.InputContext;
using TKingEngine.Internal.Window.Device;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Window.Contracts;

[ModuleServiceContract("Window", "Configuration", "Composition")]
internal interface IConfigurationChangeConsumer
{
    bool ApplyExternalConfiguration(IGameConfiguration configuration);
}

[ModuleServiceContract("Window", "Input", "Composition")]
internal interface IWindowInputServices
{
    WindowId WindowId { get; }
    IWindow Window { get; }
    IWindowInputContext GetInputContext();
}

[ModuleServiceContract("Window", "Cursor", "Composition")]
internal interface ICursorWindowServices
{
    WindowId WindowId { get; }
    IWindowContext Context { get; }
    IWindow Window { get; }
    bool RequestCursorMode(CursorMode mode);
    bool RequestCursorPosition(Vec2F<double> position);
    void BindCursorPlatformHandlers(Action<CursorMode> applyMode, Action<Vec2F<double>> applyPosition);
    void UnbindCursorPlatformHandlers();
}

[ModuleServiceContract("Window", "Graphics", "Composition")]
internal interface IGraphicsWindowServices
{
    IWindowContext Context { get; }
    IWindowDevice Device { get; }
}

[ModuleServiceContract("Window", "Composition")]
internal interface IWindowPlatformServices
{
    WindowId WindowId { get; }
    IWindow Window { get; }
    IWindowDevice Device { get; }
    void ProcessPlatformCommands();
    void StopAcceptingPlatformCommands();
    bool RequestPlatformClose(WindowId id);
}

[ModuleServiceContract("Window", "Composition")]
internal interface IWindowConfigurationServices
{
    RuntimeSettingsChangeResult ApplyRuntimeSettings(WindowSettingsChange change);
    bool ApplyExternalConfigurationOnGameThread(WindowSettingsChange change);
    void BindGameThreadDispatcher(Func<WindowSettingsChange, bool> dispatcher);
}
