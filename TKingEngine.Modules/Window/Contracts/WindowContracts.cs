using TKingEngine.API.Core.Game;
using TKingEngine.API.Module.Cursor.Modes;
using TKingEngine.API.Module.Window;
using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Context.InputContext;
using TKingEngine.Internal.Window.Device;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Window.Contracts;

[ModuleContractPolicy("Window", "Configuration", "Composition")]
internal interface IConfigurationChangeConsumer
{
    bool ApplyExternalConfiguration(IGameConfiguration configuration);
}

[ModuleContractPolicy("Window", "Input", "Composition")]
internal interface IWindowInputContract
{
    WindowId WindowId { get; }
    IWindow Window { get; }
    IWindowInputContext GetInputContext();
}

[ModuleContractPolicy("Window", "Cursor", "Composition")]
internal interface ICursorWindowContract
{
    WindowId WindowId { get; }
    IWindowContext Context { get; }
    IWindow Window { get; }
    bool RequestCursorMode(CursorMode mode);
    bool RequestCursorPosition(Vec2F<double> position);
    void BindCursorPlatformHandlers(Action<CursorMode> applyMode, Action<Vec2F<double>> applyPosition);
    void UnbindCursorPlatformHandlers();
}

[ModuleContractPolicy("Window", "Graphics", "Composition")]
internal interface IGraphicsWindowContract
{
    IWindowContext Context { get; }
    IWindowDevice Device { get; }
}

[ModuleContractPolicy("Window", "Composition")]
internal interface IWindowPlatformContract
{
    WindowId WindowId { get; }
    IWindow Window { get; }
    IWindowDevice Device { get; }
    void ProcessPlatformCommands();
    void StopAcceptingPlatformCommands();
    bool RequestPlatformClose(WindowId id);
}

[ModuleContractPolicy("Window", "Composition")]
internal interface IWindowConfigurationContract
{
    RuntimeSettingsChangeResult ApplyRuntimeSettings(WindowSettingsChange change);
    bool ApplyExternalConfigurationOnGameThread(WindowSettingsChange change);
    void BindGameThreadDispatcher(Func<WindowSettingsChange, bool> dispatcher);
}
